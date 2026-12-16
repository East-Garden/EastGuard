"""Offline encoder-only UniXcoder worker for the known synthetic suite."""
import hashlib
import json
import os
from pathlib import Path
import sys

os.environ["HF_HUB_OFFLINE"] = "1"
os.environ["HF_HUB_DISABLE_TELEMETRY"] = "1"
os.environ["TOKENIZERS_PARALLELISM"] = "false"
os.environ["TRANSFORMERS_VERBOSITY"] = "error"

from transformers import RobertaConfig, RobertaModel, RobertaTokenizer
import torch

FILES = {
    "config.json": "a7c07558348da020fb6055541fd593f21a6f0142a398da17bc452d50d3aef927",
    "vocab.json": "81c76e8f61bb1df102044d9b3d72070e3b2ac4d484b087ecb23b8633d6874f4b",
    "merges.txt": "3b84414c9f8804a621da0fd4bfe77104ef536c350baaaf3c99003356b0cc85f4",
    "tokenizer_config.json": "44b6e7a4fd703a619b6f8c297a8799f71ac14fdcb7f2d1ad8d8211649abed5e4",
    "special_tokens_map.json": "c611b1f7d416eb001ee4f293d903ea8c88e703463f1d403f1866a0352743fd00",
    "pytorch_model.bin": "6732b60037b086557e4c731c3748c99b4fec735d9ffe3c4c70061fd142e6b9d9",
}


def load(root):
    for name, digest in FILES.items():
        with (root / name).open("rb") as stream:
            if hashlib.file_digest(stream, "sha256").hexdigest() != digest:
                raise ValueError("Invalid checkpoint digest")

    torch.set_num_threads(4)
    torch.set_num_interop_threads(1)
    tokenizer = RobertaTokenizer(vocab=str(root / "vocab.json"), merges=str(root / "merges.txt"))
    config = RobertaConfig.from_json_file(str(root / "config.json"))
    model = RobertaModel(config)
    weights = torch.load(root / "pytorch_model.bin", map_location="cpu", weights_only=True)
    weights.pop("embeddings.position_ids", None)
    model.load_state_dict(weights, strict=True)
    if tokenizer.convert_tokens_to_ids("<encoder-only>") != 6 or tokenizer.pad_token_id != 1:
        raise ValueError("Incompatible tokenizer")
    return tokenizer, model.eval()


def tokens(tokenizer, text):
    pieces = tokenizer.tokenize(text)
    if len(pieces) > 508:
        raise ValueError("Input exceeds the synthetic workload limit")
    return [0, 6, 2] + tokenizer.convert_tokens_to_ids(pieces) + [2]


@torch.inference_mode()
def score(model, tokenizer, batch):
    sequences = [tokens(tokenizer, row[field]) for row in batch for field in ("name", "body")]
    width = max(map(len, sequences))
    ids = torch.tensor([s + [1] * (width - len(s)) for s in sequences])
    mask = ids.ne(1)
    hidden = model(input_ids=ids, attention_mask=mask).last_hidden_state
    pooled = (hidden * mask.unsqueeze(-1)).sum(1) / mask.sum(1, keepdim=True)
    unit = torch.nn.functional.normalize(pooled)
    scores = (unit[::2] * unit[1::2]).sum(1).clamp(-1, 1)
    return [{"id": row["id"], "cosine": float(scores[i]), "nameTokens": len(sequences[2 * i]),
             "bodyTokens": len(sequences[2 * i + 1])} for i, row in enumerate(batch)]


if __name__ == "__main__":
    tokenizer, model = load(Path(sys.argv[1]))
    print(f"ready {os.getpid()}", flush=True)
    for line in sys.stdin:
        print(json.dumps(score(model, tokenizer, json.loads(line)), allow_nan=False), flush=True)
