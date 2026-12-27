"""Build a standalone agent skill using the locally packed EastGuard CLI."""

import hashlib
import json
from pathlib import Path
import sys
import zipfile


ROOT = Path(__file__).resolve().parents[1]
PACKAGES = ROOT / "artifacts" / "packages"
SKILL = ROOT / "skills" / "eastguard"


def pack(version):
    package = PACKAGES / f"EastGuard.Cli.{version}.nupkg"
    manifest = {"version": version, "sha256": hashlib.sha256(package.read_bytes()).hexdigest()}
    archive = PACKAGES / f"EastGuard.Skill.{version}.zip"
    with zipfile.ZipFile(archive, "w", zipfile.ZIP_DEFLATED) as bundle:
        # Include only distributable resources, even when packing a developer checkout.
        for name in (
            "SKILL.md",
            "LICENSE",
            "agents/openai.yaml",
            "references/Review.md",
            "references/SPECIFICATION.md",
            "scripts/install_cli.py",
        ):
            bundle.write(SKILL / name, f"eastguard/{name}")
        bundle.writestr("eastguard/assets/cli.json", json.dumps(manifest, indent=2) + "\n")
        bundle.write(package, f"eastguard/assets/{package.name}", zipfile.ZIP_STORED)
    print(f"Packaged {archive}")


if __name__ == "__main__":
    pack(sys.argv[1])
