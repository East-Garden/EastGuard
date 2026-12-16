# Local experiment for C# method names

**Handoff for the implementation agent · 16 December 2026 · proposed work**

Determine whether a small local classifier can identify misleading or vague method names more usefully
than Roslyn alone. Deliver a runnable, opt-in experiment, reproducible measurements and a recommendation
for each check. A measured decision to keep only heuristics or drop a check is a valid result.

The [Roslyn follow-up plan](roslyn-naming-precision.md) covers the missed cases and the tests needed
to improve each rule without adding false reviews.

## Start here

Reviewed `origin/main` at `6a4124ea58c8112ae54118b4e6cedd122c627437`. The original checkout had
separate work in progress on the banner, CLI options, documentation and smoke tests. This plan uses the
upstream contracts and has no dependency on those edits. Fetch again, check the diff and reconcile drift.
Read [AGENTS.md](../AGENTS.md), the installed personal C# standard 1.0, [.editorconfig](../.editorconfig),
[README](../README.md), [roadmap](../docs/Plan.md), [architecture](../docs/Architecture.md),
[usage](../docs/Usage.md), [development guide](../docs/Development.md) and
[evaluation](../docs/Evaluation.md). Follow applicable instructions in subdirectories.

- Start an implementation branch from current main with this plan available. If the planning PR is open,
  read the plan from its branch and give each isolated worker the same revision. Preserve unrelated work.
- Use .NET 10, PowerShell 7 and trusted projects only. Use Podman for temporary containerized resources.
  Keep all examples synthetic and English in this repository. For mixed-language evaluation use a separate
  local synthetic suite outside the checkout. Publish only anonymous aggregates here.
- All new paths, commands, thresholds and IDs below are proposals. Existing verification commands are
  identified separately. Resolve minor naming and packaging details at S0 and update the runbook as built.

## What the reviewer should see

| Experimental ID | Trigger and concrete evidence | Counterexample to protect |
| --- | --- | --- |
| EXP-NAM-001 | A name promises one result but the implementation returns another, e.g. `GetMaximum` returns `Math.Min(a, b)`. | A method comparing against a minimum before returning a maximum. |
| EXP-NAM-002 | A predicate or query hides a consequential write, e.g. `IsOrderValidAsync` assigns `order.Status` and calls `UpdateAsync`. | Logging, a cache fill, a write to a local temporary or a method explicitly named `ValidateAndSaveAsync`. |
| EXP-NAM-003 | A vague name such as `ProcessData` hides a specific operation such as calculating invoice tax. Show the operation and type context. | `Save` on `InvoiceRepository`, an interface-mandated `Handle` or a framework callback. |

Emit one primary review per method and target variant. Prefer concealed writes, then contradictions, then
vagueness for overlaps. Keep secondary labels in evaluation data. Allow `clear` and `uncertain`.
Give a short factual reason with locations, e.g. “IsOrderValidAsync assigns Order.Status and calls
IOrderRepository.UpdateAsync. Should a predicate change the order?” A call alone cannot establish
that a write completed. Never generate renames or apply fixes. Suppress unsupported conclusions.

These are experimental review questions. Keep the [catalog](../src/EastGuard.Cli/Catalog/Rules.json),
canonical IDs, manual coverage, standard and release gates intact. Compare against the existing DB-08
Get/Find review on overlapping examples. Count duplicate advice separately.

## Delivery sequence and ownership

The orchestrator owns S0, S5–S7, integration, project references, solution files, shared contracts,
CLI wiring, scripts and documentation. Give each worker its ID, verified base, acceptance checks and
exclusive directories. Integrate the S0 contracts first. S1, S2 and S3 can then proceed in parallel.
Start S4 after S1. Integrate once per dependency before running S5. Serialize edits to shared files.
Use isolated worktrees or distinct output paths for concurrent builds. Run the same order if working alone.

### S0 · Establish the baseline and freeze contracts

Run the S7 verification block before changes. Record SDK, OS, CPU, commit, test counts,
package contents and CLI behavior on a tiny restored synthetic project. Confirm a fresh checkout can
run without model assets. Check licenses, native runtime support, available memory and disk before
acquiring weights. Record exact package versions, immutable model revisions, artifact hashes, tokenizer
and export procedure. Use trusted sources and explicit setup only. Do not check in weights or raw outputs.

Use a separate development runner, proposed `experiments/EastGuard.Naming`, invoked with `dotnet run`.
Keep model dependencies outside the standard CLI, analysis library and default solution restore graph.
Give the runner a separate xUnit project, proposed `tests/EastGuard.Naming.Tests`. Verify both explicitly.
On the reviewed revision, 309 Release tests passed, self-analysis completed with zero violations
and 326 reviews, and the packaged smoke test passed. Recheck these counts on your base.
The first deliverable is usable from source. Shipping flags in the standard package is a later decision.

Freeze these small contracts before delegating. Use immutable typed records and a cancellable classifier
interface owned by the experiment. Keep paths and Roslyn objects outside the classifier.

| Boundary | Required contents |
| --- | --- |
| Local method record | Project, framework, relative file, symbol signature, identifier span, evidence spans, and classifier input. Distinguish overloads and linked files. |
| Classifier input | Schema version, opaque case ID, split name, containing type, parameter and result types, bounded operations with evidence IDs. Omit file paths, comments, literals and labels. |
| Classifier result | Case ID, predicted label, optional per-label scores, abstention reason and evidence IDs. Validate IDs, labels, score range and finiteness. Resolve evidence locally. |
| Experiment report | Separate versioned JSON with completion, provider, revision, input mode, thresholds, timings, counts, skips and review items. Include one-based line and column, UTF-16 span, symbol, rule and factual reason. |

Test the contract with a fake classifier. Reject unknown or duplicate IDs, missing results, invalid scores
and invented evidence. Keep `AnalysisRun.Format` and history unchanged. No database or migration is needed.

### S1 · Build the evaluation set (depends on S0)

The corpus owner works in `experiments/fixtures/naming` and its validation tests. Begin with 24 paired
smoke examples. Expand to 300–500 labeled methods across realistic synthetic types before final scoring.
Include hard negatives, name-only and body-only edits, overloads, async wrappers, ambiguous abbreviations,
unreachable code, unfamiliar domain terms and methods whose meaning depends on the containing type.

- Record family ID, expected primary label, acceptable evidence, rationale and ambiguity in a separate
  answer key. Confirm fixtures compile and method IDs map exactly once. Keep IDs opaque to providers.
- Have an independent reviewer label cases without seeing predictions or the first labels. Resolve
  disagreements or mark them ambiguous. Report agreement and unresolved counts. Flag provisional labels
  if independent review is unavailable.
- Split by family before tuning, e.g. 50% development, 20% calibration and 30% locked test.
  Stratify by label to meet S6 sample counts. Keep near duplicates, translations and renamed variants together. Record seed and manifest hashes. Include a
  mostly-clear workload to estimate review noise. Keep its results separate from the balanced suite.

**Pass** when a validator proves complete mappings, no shared families, coverage of each label in each
partition and no answer-key data in provider input. Keep the locked key away from model developers.
Ensure S5 can build the demo from the fixtures.

### S2 · Extract facts and build the baseline (depends on S0)

The Roslyn owner works in proposed `src/EastGuard.Analysis/Naming` and focused tests in
`tests/EastGuard.Tests`. Keep extraction pure. Use the current semantic model, bound operations and
symbols to record direct returns, assignments, receivers and calls. Distinguish local writes from
changes to parameters or instance state. Skip nested functions and unreachable branches when assessing
the enclosing method. Treat unknown dispatch and indirect effects conservatively. Bound input length,
report truncation and abstain if essential evidence is lost.

Use ordinary implemented C# methods first, including expression bodies. Skip generated code and
paired migrations under existing policy, declarations without bodies, inherited naming obligations
and unsupported constructs. Count exclusions by reason. Keep a deterministic heuristic baseline,
including name splitting, contradictory operations and visible writes. Record which candidates it
would send to a model. Include a no-filter run to measure misses introduced by selection.

**Pass** paired xUnit tests for each rule and counterexample, including a non-ASCII identifier,
a nested lambda, a misleading call name on an unrelated type, shadowing and source spans. A symbol
change in a referenced project must affect the facts without changing the caller text.

### S3 · Run Laya locally (depends on S0)

The Laya owner works in the runner's `Providers/Laya` and matching experiment tests. Verify the
[.NET SDK](https://raw.githubusercontent.com/NandhaKishorM/laya/main/laya-dotnet/README.md) and
[model preparation guide](https://github.com/NandhaKishorM/laya/blob/main/laya-dotnet/MODELS.md)
against the chosen revision. Start with `Laya.Onnx` and the multilingual encoder on CPU. Keep model
files in an explicitly supplied local directory. Disable automatic downloads and remote fallback.
Reuse one session per process and measure initialization separately. Verify actual tokenizer limits,
batch support and .NET output fields before relying on them.

Compare one joint question about consistency with two independent predictions of intent. For the latter,
hide the declared name, including recursive references, from the behavior input. Give the name predictor
the signature and containing type only. Freeze question wording, option order and mapping from intent
pairs to review labels. Treat weak, conflicting or unsupported predictions as abstentions. Use local
templates and verified evidence for explanations.

Verify the adapter first with hand-built inputs. After S1 and S2 are integrated in S5, confirm
that an offline CPU run over the smoke set returns valid results with recorded provenance.
Test missing files, bad checksum, mismatched tokenizer, excessive input, cancellation and repeated runs.
Use a fake for ordinary CI. Report a blocked real run separately from passing fake tests.

### S4 · Compare with a code encoder (depends on S0, S1)

The comparison owner works in `Providers/UniXcoder` and matching tests. Check
[UniXcoder-base](https://huggingface.co/microsoft/unixcoder-base) licensing and local runtime feasibility.
Compare a split method name with the method body using normalized embeddings and cosine similarity.
Mask the declaration name and self-references. Strip comments and literal values. Run this body variant
only on synthetic data. Keep raw text in memory and separate from the shared facts-only contract.

Treat similarity as a ranking signal. Fit any cutoff on calibration data. For a common binary comparison,
score “needs review” against “clear”. For per-rule results require a deterministic mapping with evidence.
Do not invent per-rule predictions from similarity alone. Report input differences and integration cost.

**Pass** a repeatable CPU smoke run with matched and mismatched pairs, including similar vocabulary
with opposite meaning. If export or licensing blocks this comparison, document the blocker, keep the
Roslyn/Laya comparison running and mark the third arm unevaluated.

### S5 · Integrate an opt-in runner (depends on S1–S3, include S4 when available)

Reuse the trusted project loader in [AnalysisRunner](../src/EastGuard.Cli/Scanning/AnalysisRunner.cs)
and [WorkspaceScan](../src/EastGuard.Cli/Scanning/WorkspaceScan.cs). One small integration option is an
internal optional collector passed to [SourceScan](../src/EastGuard.Cli/Scanning/SourceScan.cs) with
friend access for the runner, following the existing test project pattern. Verify MSBuild registration
and build-host deployment in the runner output. Keep the dependency direction from runner to CLI.

Collect facts in the bound-model branch after existing exclusions, outside the syntax cache. Start
classification only after workspace validation succeeds. Recheck input freshness before reporting.
Keep default runs free of extraction, model initialization and extra I/O. Never persist predictions in
[FileResult.Syntax](../src/EastGuard.Cli/Runs/AnalysisRun.cs) or load models for history queries.

Proposed commands to implement and document from the repository root, after explicit model setup.
The fixture builder must create a trusted restored demo and split manifests under ignored `artifacts/`.
The local environment variable below points to a verified directory.

```powershell
$runner = 'experiments/EastGuard.Naming'
dotnet test tests/EastGuard.Naming.Tests -c Release
dotnet run --project $runner -c Release -- prepare --out artifacts/naming
$demo = 'artifacts/naming/Demo/Demo.csproj'
dotnet run --project $runner -c Release -- analyze $demo --provider roslyn --json
dotnet run --project $runner -c Release -- analyze $demo --provider laya --model-dir $env:LAYA_MODEL_DIR --json
dotnet run --project $runner -c Release -- evaluate artifacts/naming --split calibration --provider roslyn --json
```

Implement the equivalent evaluation command for each available provider, with model directory where
needed. Support `development`, `calibration` and `test`. Document exact repetition and timing commands.
Use `.csproj`, `.sln` and `.slnx` for bound analysis. Reject standalone `.cs` and `.razor` in the runner.
Preserve existing single-file behavior in EastGuard.

| Integration test | Expected result |
| --- | --- |
| Valid input, including a review or an abstention | Exit 0, explicit counts, stable order, equivalent text and JSON, no run-store writes. |
| Invalid options, URL as model path, missing model, failed binding, inconsistent response, changed inputs | Exit 2 with actionable reason. No successful empty or partial report. |
| Cancellation during loading or scoring | Exit 130, no published partial result. |
| Generated files, migrations, linked files, multi-target projects | Correct exclusions and distinct locations per variant. No cross-project reuse. |
| Fresh, repeated, dependency-only edit and configuration-only edit | Rebind every time. Compare facts and decisions with a clean run for each state. |
| Ordinary CLI with all models absent | Same canonical reporting, filters, coverage, history, compare, exit codes and package contents as baseline. |

**Pass** these cases through process tests and xUnit. Confirm offline inference with network access disabled
after dependency setup. Test the classifier in isolation from MSBuild and restore. Verify no paths, source
text, literals or credentials leak through provider logs. Inspect packaged dependencies for model runtimes.

### S6 · Measure quality and cost (depends on S5)

Use development data for design and calibration data for thresholds. Freeze the configuration, model,
fixture manifest and selection policy before the final test. Run the same locked cases through Roslyn,
Laya, the hybrid with candidate filtering and the available code encoder. Include an unfiltered arm.
Keep an independent test set for any later retuning.

- Report raw TP, FP and FN counts, precision, recall and false reviews per 100 methods for each check
  and overall. Count filtered or abstained positives as missed. Report ambiguity, exclusions, abstention
  and evidence validity separately. Show uncertainty intervals and mark empty denominators undefined.
  Break down English and mixed-language results when available. Inspect false positives and negatives.
- Measure cold process startup, model load, extraction, inference, total time, peak working set and
  disk footprint. Record CPU, thread count, runtime, batch size and input lengths. Use at least three
  cold launches and 20 warmed repetitions. Report median and p95 for warmed runs. Compare with the
  same workspace scan without classification. Exercise 10, 100 and 1,000 methods, including a one-method
  edit. Record actual rescored counts. A ten-candidate microbenchmark cannot establish incremental cost.
- Proposed promotion criteria per rule are at least 90% precision and 70% recall on the locked set,
  with at least 20 positive cases and 20 predicted positives for a provisional decision. Aim for under
  two seconds added p95 on the one-edit workload of 100 methods. Report cold CLI overhead separately.
  Require zero unsupported evidence and zero inference traffic or per-call fees. Flag insufficient samples.
- Prefer the simplest passing approach. Retain a model only if it finds additional true cases at
  comparable precision or reduces false reviews at comparable recall within budget. Show the paired
  counts and latency difference. If evidence is weak or cost is too high, leave it in the runner.

**Pass** when the comparison is reproducible and every rule has a supported recommendation or an
explicitly unresolved measurement. A failed quality target blocks promotion, not reporting the experiment.

### S7 · Verify and hand off (depends on S6)

Run the existing checks below from the repository root at S0 and again after integration. Check each
native command's exit code. Let the smoke script interpret expected failures internally.

```powershell
./tests/Verify-Sources.ps1
./tests/Verify-Standard.ps1
$version = (./scripts/Get-PackageVersion.ps1).Version
dotnet restore EastGuard.slnx
dotnet build EastGuard.slnx -c Release --no-restore -p:Version=$version
dotnet test EastGuard.slnx -c Release --no-build
$json = dotnet run --project src/EastGuard.Cli -c Release --no-build -- analyze EastGuard.slnx --no-save --json
if ($LASTEXITCODE) { throw 'Self-analysis failed.' }
$result = $json | ConvertFrom-Json
if (!$result.complete -or $result.violations -ne 0) { throw 'Check self-analysis output.' }
dotnet pack src/EastGuard.Cli -c Release --no-build -o artifacts/packages -p:Version=$version
./tests/Verify-Tool.ps1
```

Also run S5 commands and the real offline matrix from S6. Add model-free experiment tests to verification
without requiring model artifacts on CI. Document setup, exact commands, hardware, anonymous aggregates,
limitations and per-rule decisions in proposed `docs/ExperimentalNaming.md`. Link from the roadmap.
Keep raw case output, model files and machine-specific paths outside commits.

Each worker reports ID, files, contracts, commands, results, blockers and integration steps. The
orchestrator verifies the integrated tree, reports baseline differences, skipped checks and reasons,
and includes one synthetic review and one protected counterexample. Label missing real inference or
locked evaluation as incomplete. Follow the project PR workflow. Leave merging to the maintainer.

## Future option · user-configured hosted model

**Deferred beyond S7.** Keep the classifier boundary transport-independent. This experiment adds no HTTP
client, endpoint flag, secret handling, service deployment or fallback. A later proposal should settle
the API protocol and data policy with the user before sending any project information.

- Require explicit hosted selection and a user-controlled HTTPS URL outside repository-controlled config.
  Default to local. Never let a project, model failure or redirect silently select a destination.
- Define a versioned request and response, model identifier and capabilities. Show the exact destination
  and fields before opt-in. Even identifiers can be sensitive. Minimize payloads, keep paths, bodies,
  literals and comments local by default, and review retention, authentication and cost limits.
- Keep secrets out of arguments, reports and logs. Specify timeouts, cancellation, bounded batches,
  response validation and handling for authentication errors, rate limits and outages. Distinguish an
  unavailable service from an uncertain prediction.
- Test against a local stub in Podman with synthetic data. Verify zero requests in local mode, explicit
  destination selection, redaction, redirects, malformed responses, timeouts and parity on fixed cases.
  Re-run the quality and latency comparison before recommending hosted use.
