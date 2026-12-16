# Experimental method naming · 16 December 2026

**Follow-up.** The [updated Roslyn report](RoslynNaming.md) compares the original and selected
rules, records independent results and repeats the CPU measurements for all providers.
The results below describe the initial experiment.

**Keep the Roslyn hidden-write check for a wider opt-in pilot. Leave all three IDs out of the
released catalog.** The two model approaches cost more and did not improve the trade-off on this
synthetic workload. No service, credentials, hosted inference, fixes or renaming are involved.

| Review | Decision | Locked evidence |
|---|---|---|
| EXP-NAM-001 · contradictory result | Keep narrow examples for research. Defer promotion. | Two correct predictions out of 24 positives. Arithmetic, set operations, units and lookup promises often need more context. |
| EXP-NAM-002 · concealed write | Continue with Roslyn alone on new independently labeled families. | 21 of 24 positives, no false reviews. The only rule meeting the provisional quality, sample and timing criteria. |
| EXP-NAM-003 · vague name | Keep manual. Do not expand the word list from these results. | 14 of 24 positives and one false review. Only 15 predictions. Domain terms change the meaning of apparently generic words. |

For example, `IsOrderValidAsync` assigns `Order.Status` and calls `IOrderRepository.UpdateAsync`.
Should a predicate change the order? The call does not prove a successful save.
`ValidateAndSaveAsync` with the same body advertises the change and gets no review. A minimum used only
as a guard before returning a maximum also stays clear. Each project and target gets one primary
question per method, with writes taking precedence over contradictions and then vagueness.

## Run without models

Use PowerShell 7 and .NET 10 from the checkout root. Load only trusted, restored SDK projects.
MSBuild may execute project code and write intermediates. Use a fresh ignored directory for preparation.
The runner also accepts trusted `.sln` and `.slnx` paths. Standalone C# and Razor remain available
only through the ordinary CLI.

```powershell
$runner = 'experiments/EastGuard.Naming'
$root = 'artifacts/frozen'
$demo = "$root/Demo/Demo.csproj"
dotnet test tests/EastGuard.Naming.Tests -c Release
dotnet run --project $runner -c Release -- prepare --out $root
dotnet run --project $runner -c Release -- analyze $demo --provider roslyn --json
dotnet run --project $runner -c Release -- evaluate $root --split calibration --provider roslyn --json
```

Preparation writes the demo, split manifests and 10, 100 and 1,000 method benchmark projects.
It restores only against local sources. A modified demo or manifest fails evaluation. Use a new directory
after a fixture update. The benchmark alternates one name in its own generated `Selection.cs`.
Never point preparation or benchmarking at a reference project.

The [runner](../experiments/EastGuard.Naming) references the existing CLI. An optional internal
collector runs after generated-file and paired-migration exclusion, outside the syntax cache.
The runner binds every variant on each run, validates the graph before scoring, then checks known
inputs again. The [existing freshness limits](Architecture.md#reuse-and-freshness) still apply.
Regular CLI commands never load these classifiers. The experiment is outside the solution, IDE assembly,
rule catalog, coverage, package graph and history format. It never writes a run snapshot.

Exit 0 includes review questions and abstentions. Exit 2 means invalid input, changed inputs, a failed
workspace or a provider failure. Exit 130 means cancellation, observed between synchronous native calls.
Only completed reports reach stdout. Omit `--json` for text. JSON schema 1 has separate provider, revision,
mode, threshold, counts, skip reasons, timings and reviews. Locations carry a zero-based UTF-16 start and
length, plus one-based physical line and column. Review paths are relative to the target directory.
Evaluation includes local case outcomes, secondary labels, abstentions, paired differences and evidence
checks. Treat these reports as local data. `binaryFlags` counts similarity flags separately from reviews.

## Explicit CPU setup

The tested setup used Windows 11 x64, PowerShell 7, .NET SDK 10.0.405, runtime 10.0.16, Roslyn 5.9.0,
uv 0.11.21 and Python 3.11.15. Allow several GB of temporary space. Setup needs network access to
the official repositories and package registries. It writes ignored artifacts and uses local tool caches.
Use trusted directories and keep both the model files and their checksum manifests under your control.

```powershell
./scripts/Prepare-NamingModels.ps1
$sdk = (Resolve-Path 'artifacts/sdk/laya-4f71f1ce525413573d9e3e83bbe7de76a05ae102/laya-dotnet').Path
$env:LAYA_MODEL_DIR = (Resolve-Path artifacts/onnx/multilingual).Path
$env:EASTGUARD_PYTHON = (Resolve-Path artifacts/venv/Scripts/python.exe).Path
dotnet build $runner -c Release -p:LayaSdkDir=$sdk
$env:EASTGUARD_TEST_LAYA = $env:LAYA_MODEL_DIR
dotnet test tests/EastGuard.Naming.Tests -c Release -p:LayaSdkDir=$sdk
$env:EASTGUARD_TEST_LAYA = $null
$dll = "$runner/bin/Release/net10.0/EastGuard.Naming.dll"
dotnet $dll analyze $demo --provider laya --model-dir $env:LAYA_MODEL_DIR --json
dotnet $dll evaluate $root --split smoke --provider independent --model-dir $env:LAYA_MODEL_DIR --json
dotnet $dll evaluate $root --split calibration --provider unixcoder --model-dir artifacts/models/unixcoder --json
```

Use `-Provider laya` or `-Provider unixcoder` for just one checkpoint. A model-free build omits the
SDK. Rebuild with `-p:LayaSdkDir=$sdk` before using Laya again. Keep provider startup separate from
restore. On other platforms verify native libraries and adjust the virtual environment path.
The [setup script](../scripts/Prepare-NamingModels.ps1) pins the SDK archive and every model file.
[Python versions](../scripts/naming-requirements.txt) include CPU PyTorch 2.15.0, Transformers 5.27.1,
ONNX 1.23.2, onnxscript 0.7.2, ONNX Runtime 1.32.0 and safetensors 0.8.0.

- [Laya multilingual](https://huggingface.co/convaiinnovations/laya/tree/ed6524f5ce8961e6b8dbd25004fa9b8ac8e80ec5/multilingual)
  and its [SDK](https://github.com/NandhaKishorM/laya/tree/4f71f1ce525413573d9e3e83bbe7de76a05ae102/laya-dotnet)
  declare Apache-2.0. The NuGet flat-container lookup returned 404 here. The optional project reference
  builds Laya.Onnx 0.1.0 from the pinned source with native ONNX Runtime 1.30.0 and Tokenizers.DotNet 1.4.1.
  The [upstream exporter](https://github.com/NandhaKishorM/laya/blob/4f71f1ce525413573d9e3e83bbe7de76a05ae102/laya-dotnet/MODELS.md)
  ran against local mmBERT weights with `--verify`, opset 18. Both reference cases and all 36 shape
  combinations passed. The maximum absolute logits difference was 0.000005245. Export took 115 s.
  Export hashes can vary across environments. SHA-256 of this graph was
  `da039493bf1c9dd43af36203c1894217961181ba3bbb1a932eeea6fa74213b8a` and its data sidecar was
  `f01238e183ace77661282e4eb2dd9b872c7044cb9678f904cf409e6cc1146d09`.
  The runner verifies five files, the matched tokenizer and its derived cache. A checksum stored beside
  a model detects corruption and does not authenticate an untrusted export.
- [UniXcoder-base](https://huggingface.co/microsoft/unixcoder-base/tree/5604afdc964f6c53782a6813140ade5216b99006)
  declares Apache-2.0. The original PyTorch weights are loaded locally with `weights_only=True` and a
  strict state dictionary after removing the legacy positional buffer. No export or remote code is used.
  A separate Python child uses RoBERTa byte-pair vocabulary and merges with the
  [encoder-only sequence and pooling](https://github.com/microsoft/CodeBERT/blob/master/UniXcoder/unixcoder.py).
  One session per process consumes length-bounded JSON lines over local pipes.

## Reproduce the comparison

Run the following after setup. To repeat the network-restricted experiment, disable external networking
for the quality processes after preparation. The compiler-only mode binds verified synthetic templates
against local runtime assemblies. It avoids restore and the MSBuild pipe and does not itself enforce
a network policy. Omit `-CompilerOnly` for workspace quality runs. On this host the restricted sandbox
blocked even local build-host pipes. Smoke and calibration also ran with MSBuild. The 75 calibration
outcomes matched for all five arms, including the cosine scores. The cost runs always use the full
trusted loader. They need local process communication.

```powershell
./scripts/Measure-Naming.ps1 -Root $root -Stage quality -CompilerOnly
./scripts/Measure-Naming.ps1 -Root $root -Stage cost
$stats = ./scripts/Summarize-Naming.ps1 -Root $root -CompilerOnly
$stats | ConvertTo-Json -Depth 12 | Set-Content "$root/summary.json"
dotnet $dll benchmark $root --provider roslyn --size 100 --repeat 20 --json
```

The [measurement script](../scripts/Measure-Naming.ps1) accepts `-Providers` to select arms.
The [summary script](../scripts/Summarize-Naming.ps1) needs the `none` baseline. Raw JSON and timing
samples stay in the ignored directory. For a single evaluation choose `development`, `calibration`,
`test`, `noise` or `smoke`. UniXcoder requires the calibrated `--threshold` on all other splits.
Both runtime paths are CPU-only. No endpoint, secret handling, downloads during inference, remote
fallback or per-call fees are part of the experiment. No packet capture was used.

### Inputs and decisions

The [corpus and labeling procedure](../experiments/fixtures/naming/README.md) cover 420 synthetic
methods across 102 families. A second agent independently labeled the source before seeing any answers
or predictions. Agreement was 415/420. Five unresolved differences are among 14 ambiguous cases.
Development has 150 examples including 24 smoke cases, calibration 75, locked test 147 and noise 48.
Seed 20261216. The scorer checked complete one-to-one mappings, compilation and family separation.
The frozen manifest SHA-256 is `96cd2dae85eeb505439591ce60491ed6b4410e9bc7520b768975c41f7d4596d7`.
The key hash is `ee4620fa644117fc6ba92cf1b4295d1860ceaf7e680c414f15be0198a29b2977`.
No model developer used the locked key. Future tuning requires a new untouched test set.

1. Roslyn uses control-flow reachability, symbol identity, direct returns, calls and assignments.
   [The baseline](../experiments/EastGuard.Naming/Roslyn/RoslynClassifier.cs) splits identifier words,
   matches selected opposite results, looks for externally visible writes and checks generic names
   against concrete operations. It ignores nested functions, incidental cache or log activity and
   known naming obligations. It cannot prove indirect writes, alias ownership or general business intent.
   Unknown receivers are treated conservatively. Limits are 24 operations, 12 parameters, 160 UTF-16 units
   per field and 2,048 in aggregate. Truncated methods abstain.
2. Providers receive a versioned opaque ID, split, name, type signature and bounded operations with
   evidence IDs. Paths, source bodies, literals, comments and answers stay outside this contract.
   Only local facts can support a review. Unrecognized or duplicate results, invalid probabilities
   and invented evidence fail the run. [Laya questions and ordering](../experiments/EastGuard.Naming/Providers/Laya/LayaClassifier.cs)
   are fixed. Joint mode asks about consistency. Independent mode predicts intent from the signature
   and from behavior with the declared name and recursion masked. A fixed intent table chooses the label.
   Both use a preselected confidence floor of 0.5, including both independent answers. Ties, weak or
   unsupported choices and dropped tokens abstain. Maximum 1,024 tokens including a 256-token head.
   Hybrid sends only candidates selected by the baseline vocabulary to the same joint model.
3. [UniXcoder](../experiments/EastGuard.Naming/Providers/UniXcoder) compares a split name to an in-memory
   synthetic body stripped of comments, literal values and self-references. The declaration is omitted.
   It mean-pools nonpadding states, L2-normalizes and uses cosine similarity. Each sequence allows 508
   content tokens and four markers. Calibration maximized binary F1, breaking ties toward fewer flags.
   Similarity at or below 0.3511890769004822 flags a pair. It cannot assign a rule or explain a review.

### Locked English results

All arms saw the same 147 methods. Three ambiguous cases were set aside. Each rule has 24 positives.
There are 72 clear cases and no excluded locked methods. A filtered or abstained positive counts as missed.
Overall measures the binary question of any review. Per-rule counts use the primary label only.
The proposed thresholds were precision at least 90%, recall at least 70%, at least 20 actual and
20 predicted positives, no unsupported evidence and added p95 under two seconds on the 100-method edit.

| Approach | TP / FP / FN / TN | Precision | Recall | Accuracy | False / 100 | Abstentions |
|---|---|---|---|---|---|---|
| Roslyn | 37 / 1 / 35 / 71 | 97.4% | 51.4% | 75.0% | 0.69 | 0 |
| Laya joint | 1 / 0 / 71 / 72 | 100% | 1.4% | 50.7% | 0 | 138 |
| Filtered joint | 1 / 0 / 71 / 72 | 100% | 1.4% | 50.7% | 0 | 76 |
| Laya independent | 6 / 0 / 66 / 72 | 100% | 8.3% | 54.2% | 0 | 122 |
| UniXcoder binary | 45 / 25 / 27 / 47 | 64.3% | 62.5% | 63.9% | 17.36 | 0 |

| Rule and approach | TP / FP / FN | Precision (95% interval) | Recall (95% interval) | False / 100 |
|---|---|---|---|---|
| 001 Roslyn | 2 / 0 / 22 | 100% (34–100) | 8.3% (2–26) | 0 |
| 002 Roslyn | 21 / 0 / 3 | 100% (85–100) | 87.5% (69–96) | 0 |
| 003 Roslyn | 14 / 1 / 10 | 93.3% (70–99) | 58.3% (39–76) | 0.69 |
| 001 joint and filtered, each | 1 / 0 / 23 | 100% (21–100) | 4.2% (1–20) | 0 |
| 002 and 003 joint and filtered, each | 0 / 0 / 24 | Undefined | 0% (0–14) | 0 |
| 001 and 003 independent, each | 0 / 0 / 24 | Undefined | 0% (0–14) | 0 |
| 002 independent | 6 / 0 / 18 | 100% (61–100) | 25% (12–45) | 0 |

Intervals use Wilson's binomial method. Related cases within families make them descriptive.
The JSON includes these intervals for precision, recall and accuracy, with null for undefined rates.
Both joint runs lost 36 true Roslyn reviews and removed its one false review. Independent lost 31
and removed one false review. Neither added a true case. The filter sent 79 of 147 methods and left
23 positives outside selection. It did not change the joint model's true positives. Of the 144
adjudicated cases, joint mode abstained 138 times. Unsupported choices accounted for most abstentions.
Every emitted review cited a valid local span matching a permitted evidence fragment. This can still
be unhelpful. Roslyn flagged `CalculateWork` even though pressure times volume describes work.
It missed the increment in `CurrentPage()` and unfamiliar query verbs. No tuned rerun followed inspection.

UniXcoder added 23 true cases, lost 15 and added 24 false flags relative to Roslyn. It flagged valid
slug creation and optional lookup code, and missed wrong unit conversions. The ranking varied sharply
with vocabulary. In a separate paired probe, `GetMaximum` against `Math.Max` scored 0.431 and against
`Math.Min` 0.254, identically on two repetitions. The separate mostly-clear suite had 43 clear and
three positive labels after two ambiguous rows were excluded. Two clear contract methods were skipped
by extraction. Roslyn found two positives without false reviews. All Laya modes missed all three and
produced no false reviews. UniXcoder found two with 22 false flags (47.83 per 100).

No DB-08 reviews fired on the balanced examples. The nullable lookup belongs to a directory type.
A [separate four-method repository control](../tests/EastGuard.Naming.Tests/MetricsTests.cs) produced two
DB-08 reviews and one naming review on a shared method. One concerned nullability and the other a
concealed write, so there was one location overlap and zero duplicate recommendations.

A separate local sensitivity check translated just the method identifiers on the 24 development smoke
examples into Swedish, retaining English types and operations. No translation entered the repository or
calibration. With 12 positives and 12 clear examples, all evidence-backed modes missed every positive.
The filter selected zero. Joint abstained 21 times and independent 24. UniXcoder flagged all 24.
These correlated translations are a warning about language dependence. Only anonymous counts are retained.

## Measured cost

Windows 11 x64 build 26300, Ryzen 5 3600 (6 cores, 12 logical processors), about 16 GiB RAM,
7 GiB available and 217 GiB free disk at setup. CPU only. Laya used four intra-op threads, one
inter-op thread and batches of up to eight questions. UniXcoder used four Torch threads, one
inter-op thread and eight pairs per batch. Roslyn classified sequentially. SDK workspace loading
retained its normal concurrency. The machine was shared. Some setup, tests and other measurement
processes overlapped. These observations establish order of magnitude, not isolated throughput.

Three new launches per arm timed 100 methods from process start through output. The residual includes
launch, serialization and shutdown. Load includes artifact validation and initialization. The 10 and
1,000 columns show one in-process total each on separate fresh launches. Times are milliseconds.
Peak MiB is the largest primary-process working set across cost runs. The Python interpreter peak is
shown separately. These independent peaks cannot be added to compute a simultaneous peak.
Build hosts are excluded.

| Mode | Cold wall median | Residual | Model load | 10 | 1,000 | Peak MiB | Tokens |
|---|---|---|---|---|---|---|---|
| Workspace | 4,014 | 145 | 0 | 3,876 | 4,123 | 245 | — |
| Roslyn | 5,401 | 200 | 0 | 3,762 | 4,969 | 239 | — |
| Joint | 17,666 | 323 | 5,449 | 10,961 | 75,838 | 1,197 | 52–64 |
| Filtered joint | 10,601 | 253 | 4,335 | 8,983 | 33,091 | 1,211 | 53–64 |
| Independent | 21,815 | 317 | 3,899 | 9,056 | 111,796 | 1,195 | 45–57 |
| UniXcoder | 16,953 | 210 | 9,212 | 14,079 | 36,739 | 246 + separate 1,305 worker | 5–14 |

For each warm series a separate initial run opened the session. Each of the next 20 runs changed
one name, reloaded the full workspace, rebound methods, rescored and checked freshness. Responses
were never cached. The fixed mix repeats ten-method blocks with three candidates, using distinct
containing types. Counts scale from 3/10 to 300/1,000 for the filter and 10/10 to 1,000/1,000 for
unfiltered classifiers. Values below are median / nearest-rank p95 in milliseconds. Extraction is part
of workspace time. Added p95 subtracts the baseline percentile. Its small negative value for Roslyn
reflects variation between runs.

| Mode | Rescored / edit | Extraction | Scoring | Total | Added p95 |
|---|---|---|---|---|---|
| Workspace | 0 | 0 | 0 | 1,295 / 1,633 | — |
| Roslyn | 100 | 7.6 / 29.5 | 0.27 / 0.55 | 1,342 / 1,528 | −105 |
| Joint | 100 | 6.1 / 31.7 | 6,226 / 7,616 | 7,765 / 9,094 | 7,461 |
| Filtered joint | 30 | 6.1 / 38.2 | 2,479 / 2,872 | 3,992 / 4,972 | 3,339 |
| Independent | 100 | 4.8 / 35.9 | 10,844 / 12,341 | 12,201 / 13,773 | 12,140 |
| UniXcoder | 100 | 4.1 / 23.2 | 2,658 / 3,153 | 3,872 / 4,662 | 3,029 |

The UniXcoder row uses a repeat measuring the actual interpreter PID because the Windows virtual
environment launcher underreported memory. The Laya directory occupied 1,341,079,222 bytes including
export fixtures and the derived tokenizer.
UniXcoder weights and tokenizer files occupied 505,193,938 bytes. These exclude SDK, runtime, virtual
environment and download caches. The test split had 53–89 joint tokens, 54–86 filtered, 45–80 per
independent question and 5–37 per UniXcoder sequence. The fully restored demo scored 418 methods,
skipped five declarations and two contract implementations, and returned 101 Roslyn reviews in 5.24 s
versus five joint reviews and 398 abstentions in 48.93 s. These single-run counts include ambiguous cases.

## Verification and limits

The [implementation plan](../plans/local-semantic-naming.md) was already merged at the initial base
`2e6d372`. The ordinary solution passed 328 Release tests before and after the change. Self-analysis
was complete with zero violations both times. Reviews rose from 368 to 369 because MET-05 flagged
the fourth parameter on `AnalysisRunner.AnalyzeAsync`. A one-file project returning the minimum under a
maximum name still yielded zero violations and two ordinary reviews.

The measurements above precede integration of upstream progress reporting and release changes from
`7b834d7`. The runner passes null for progress and supplies the collector separately. Both updated
main and the merged feature branch passed 343 Release tests and reported zero violations and 375
reviews. The progress parameter already triggers MET-05 upstream. No suppression was added.
The merged runner reproduced the frozen manifest, every locked Roslyn decision and the Laya CPU smoke
outcomes. The cost matrix was not repeated for this progress-only loader change.

The model-free experiment passed 87 tests with the opt-in CPU theory skipped. The SDK build passed
89 including both real CPU variants. Project loading, changed dependencies and configuration,
linked and generated files, migrations, multi-target solutions, cancellation, invalid responses and
freshness have regression tests. Version verification and the CLI and analyzer package smoke checks
passed on the initial 0.6.0 build and the merged 0.7.0 build.
The CLI and analyzer packages retained 123 and six entries, respectively. Their file inventories
match the baseline apart from generated package metadata names. Neither includes model dependencies.
The installed personal standard was absent at its expected path. Both runs verified the hash-pinned
archived original through Verify-Sources and Verify-Standard with an explicit path.

This experiment estimates behavior on synthetic families only. A reproducible decision about promotion
needs new independent samples, prevalence estimates and a less variable performance environment.
Keep mixed-language rules, broad inference, product flags and hosted services deferred.
