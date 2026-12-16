# Architecture and rule development

## Components

The CLI and test projects target .NET 10. The solution selects a 10.0 SDK feature band through `global.json`.
The verified combination is SDK 10.0.403, Roslyn 5.9.0, and C# 14 on Windows.
Other SDKs, older project formats, and IDE hosts need separate compatibility testing.

1. `EastGuard.Analysis` accepts Roslyn syntax trees, text, and semantic models. Each
   `Observation` carries a stable diagnostic ID and a zero-based UTF-16 span.
   The same .NET Standard 2.0 assembly ships in `EastGuard.Analyzers` under `analyzers/dotnet/cs`.
   It compiles against Roslyn 4.8 and uses the host's Roslyn assemblies at runtime.
   `EastGuardAnalyzer` runs once per semantic model, checks migration pairing, and reports
   source locations through Roslyn. Generated code is subject to both Roslyn and EastGuard
   exclusions. Tests compare descriptors to the CLI catalog. The analyzer has no MSBuild,
   storage or CLI dependency. The host controls analysis scope, scheduling and severity.
2. `EastGuard.Cli` loads inputs, classifies observations, and reports results. `AnalysisRunner`
   separates single-file parsing from workspace analysis. `WorkspaceScan` compares declared projects
   with the actual graph. `ProjectValidation` checks target variants and restore evidence.
   `SourceScan` applies the current file policy, builds file results and binds symbols.
3. `RunStore` writes each versioned JSON snapshot to a temporary file before renaming it.
   The name includes a checksum to detect corruption. `Report` produces text summaries and JSON.
   Queries read saved metadata and verify known inputs without starting MSBuild.
4. `EastGuard.Tests` exercises observable outcomes with xUnit. The CLI exposes internals to this
   test assembly. `Verify-Tool.ps1` invokes the locally installed package in separate processes.

All implementation and documentation use English. The canonical rule IDs and the external standard
remain unchanged. Synthetic examples intentionally include invalid code. Framework callbacks are
used for cancellation, LINQ, and xUnit. No style exemption is configured for EastGuard itself.

## Loading and diagnostics

The workspace uses Microsoft.CodeAnalysis.CSharp.Workspaces and Workspaces.MSBuild.
[Microsoft.Build.Locator](https://learn.microsoft.com/en-us/visualstudio/msbuild/find-and-use-msbuild-versions)
registers the installed MSBuild runtime. Compile-time MSBuild package references exclude runtime assets.
SolutionPersistence reads both solution formats. NuGet.Versioning compares declared version ranges
with restored ranges. The package smoke test verifies the actual build host and dependency resolution.

Successful compilation alone cannot establish that an unused package was restored.
EastGuard checks the evaluated assets path, project identity, target frameworks, restore errors,
direct dependencies and package directories. Workspace failures, unresolved types, missing inputs
and zero eligible documents all result in an incomplete run. Check `complete` before interpreting
counts. The supported scope is restored SDK-style C# projects with standard PackageReference behavior.
Custom imports, framework aliases or build configurations can require additional validation.

A real solution exposed a mismatch between the pilot's Roslyn 5.0 and the SDK's Razor compiler
dependency on 5.9. The host now uses the matching Roslyn version. Source-generated types participate
in binding. When the compiler reports warnings promoted to errors, `CompilationCheck` runs the project's
diagnostic suppressors and retains unsuppressed errors. No compiler error ID is globally exempted.
The smoke test checks the same nullable warning with and without a suppressor. Other analyzer rules
are outside this verification. This is a design-time check, with no promise of build or test equivalence.

The file policy prioritizes `generated_code` over generated-name and header heuristics.
Source generator output contributes symbols without becoming a style target. The workspace also
excludes a migration paired with its designer. This requires a single partial class in one namespace,
a bound base type of Microsoft.EntityFrameworkCore.Migrations.Migration from the relational assembly
and another declaration of that symbol in the matching .Designer.cs file. A folder name alone never
triggers exclusion. The source pair still participates in compilation and input verification.
Individual generated members within mixed source files are outside the current policy.
Razor markup, CSS and JavaScript have no style checks.

## Rule catalog

[Rules.json](../src/EastGuard.Cli/Catalog/Rules.json) is the single maintained matrix and an embedded
resource. `rules --all --json` returns the complete view with defaults filled in. The original standard
governs meaning. `Verify-Standard.ps1` checks its SHA-256 and ordered groups of IDs. The 262 source
headings yield 264 catalog groups after two approved splits. The title translations are maintained
in English. The hash detects changes in the source, not translation errors.

| Field | Interpretation |
|---|---|
| ids, title | Canonical IDs and English summary of the relevant decision. |
| classification | A direct, P project-dependent, S review signal, M manual or other verification. |
| status | covered for the stated scope, partial for a subset, unimplemented for future work. |
| method, exceptions, limitations | Detection method, exemptions and boundaries. Future methods are proposals. |
| tests, canFix | Test support and fix availability. Actual results belong in the evaluation record. |
| checks, action | Stable EG IDs, messages, rationale and recommended next step. |

VAR-02 is a signal because replacing collection construction can change the concrete type or constructor
behavior. FMT-07 and FMT-09 own the trailing comma and blank line before return, respectively.
FMT-06 and FMT-08 remain unimplemented. Current technical classification gives 15 A, 22 P, 134 S
and 100 M. This assessment changes no requirements in the personal standard.

### Boundaries

- [IDE0039](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/ide0039)
  concerns choosing a lambda or local function. Disabling it cannot detect existing local functions.
  CS-06 examines the actual declarations, including static ones.
- [IDE0011](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/ide0011)
  has multiple brace preferences. [IDE0161](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/ide0160-ide0161)
  depends on a file-scoped preference. EastGuard uses syntax and effective options across both
  individual files and projects and does not import duplicate IDE findings.
- Global types count as STR-03 violations. Pure top-level programs and using-only files are exempt.
  Block style configured locally turns a block namespace into a review item. Brace settings
  `false` and `when_multiline` conservatively trigger review for FL-02. Disabling an IDE diagnostic
  alone does not establish a conflicting preference.
- LINQ-05 binds adjacent extension calls with both method names on the same line. Type identity,
  assembly name and public key token must match Enumerable or Queryable. Older facades, conditional
  access, intervening parentheses and static invocation syntax may be missed.
- FMT-03 measures physical UTF-16 units including strings and inactive text. A long line only prompts
  review. DOK-07 examines active region openings. FL-02 keeps else-if branches together.
- ARK-02 uses the project graph and an explicit, complete file-to-role mapping. It traverses each
  presentation variant breadth-first and retains one shortest route per application destination.
  The evidence concerns reachability. It does not prove that a specific repository is called.

## Reuse and freshness

Each analysis opens the current graph. Only pure syntax observations from a completed last run
with the same engine are reusable. Module IDs cover the CLI with its catalog, the rule library and
Roslyn. Keys include source content, language version, source kind, documentation mode, preprocessor
symbols and parser features. Symbols and feature keys are ordered deterministically to avoid misses
between processes. Generated status, migration pairing, local policy, symbol names, project roles
and semantic checks are evaluated against the current graph.

Queries verify hashes of known inputs, including generator inputs and the optional role profile.
Directory inventories capture newly added source files regardless of modification time.
The inventory skips bin, obj, .git, .vs and linked directories. New external imports, linked files,
environment changes and a different SDK can require a new analysis. No global snapshot lock is held.
Checksums detect corruption without authenticating a sender. Use trusted history directories.

## Adding a check

1. Read the original decision and its exceptions. Check for an existing IDE or CA equivalent.
   Verify the pinned standard. Review any source changes before updating the checksum.
2. Add positive examples, counterexamples, boundary conditions and invalid input tests.
   For semantic rules, change a dependency without editing the caller and compare with a full run.
3. Assign an unused EG ID, update one catalog entry, and document coverage, exceptions, tests,
   rationale and action. Never recycle an ID. Establish precise ownership before activating
   a grouped heading. Select the required project or document scope and test the coverage counts.
4. Run matrix verification, Release tests, package verification and self-analysis.
   Compare fresh and reused results. Version incompatible changes to stored data and test old runs.
