# Architecture and rule development

## Components

The CLI and test projects target .NET 10. The solution selects a 10.0 SDK feature band through `global.json`.
The verified combination is SDK 10.0.403, Roslyn 5.9.0, and C# 14 on Windows.
Other SDKs, older project formats, and IDE hosts need separate compatibility testing.

1. `EastGuard.Analysis` accepts Roslyn syntax trees, text, and semantic models. Each
   `Observation` carries a stable diagnostic ID and a zero-based UTF-16 span.
   The same .NET Standard 2.0 assembly ships in `EastGuard.Analyzers` under `analyzers/dotnet/cs`.
   It compiles against Roslyn 4.8 and uses the host's Roslyn assemblies at runtime.
   `EastGuardAnalyzer` uses semantic model, additional-file and compilation actions. Both hosts
   share the C# checks, Razor scan, project checks and graph traversal. The analyzer builds its
   descriptors from the embedded CLI catalog. Generated code is subject to both Roslyn and
   EastGuard exclusions. The host controls scheduling, severity and the display of diagnostics.
2. `EastGuard.Cli` loads inputs, classifies observations, and reports results. `AnalysisRunner`
   separates single-file parsing from workspace analysis. `WorkspaceScan` compares declared projects
   with the actual graph. `ProjectValidation` checks target variants and restore evidence.
   `SourceScan` applies the current file policy, builds file results and binds symbols. The CLI
   can export the evaluated graph and project roles as a local additional file for the analyzer.
3. `RunStore` writes each versioned JSON snapshot to a temporary file before renaming it.
   The name includes a checksum to detect corruption. `Report` produces text summaries and JSON.
   Queries read saved metadata and verify known inputs without starting MSBuild.
4. `EastGuard.Tests` exercises observable outcomes with xUnit. The CLI exposes internals to this
   test assembly. `Verify-Tool.ps1` invokes the locally installed package in separate processes.

All implementation and documentation use English. The canonical rule IDs remain stable. The approved
MET-04 amendment is documented in the [implementation history](sources/README.md). Synthetic examples intentionally include
invalid code. Framework callbacks are
used for cancellation, LINQ, and xUnit. No style exemption is configured for EastGuard itself.

## IDE quick actions

`EastGuard.CodeFixes` targets .NET Standard 2.0 and Roslyn Workspaces 4.8. The analyzer package
places the two assemblies together under `analyzers/dotnet/cs`. The project reference only orders
the build. The compiler analyzer and CLI have no runtime dependency on the fix assembly.
The IDE supplies Workspaces and composition services. Build diagnostics retain their existing IDs,
severity and configuration.

Both C# providers use the document snapshot that produced the diagnostic. They skip stale trees
and syntax diagnostics. `LayoutFixProvider` reparses edits and checks syntax equivalence for
trivia-only changes. It supports Roslyn's batch fixer. Overlapping changes can require a second
pass. It skips ambiguous edits such as multiple namespace blocks, comments in whitespace gaps,
and lines that cannot be wrapped at supported syntax boundaries.

`ReviewFixProvider` offers one change at a time. Symbol renames use the Roslyn solution renamer.
File renames depend on workspace support. Other edits are rebound in the changed document,
which must compile without errors or CS86xx warnings. This check does not verify every caller,
dependent project, configuration or runtime effect. For example, making a property init-only can
break assignments elsewhere and awaiting a forwarded task can change how exceptions surface.

The provider checks names across partial declarations before lifting a local function. It skips
conflicts with inherited members, statically imported helpers and sibling local functions.
Arguments stay inside calls that the compiler can omit, including unimplemented partial methods.
Switch conversion requires identity conversions for every returned expression and skips NaN
and reference identity comparisons where constant patterns can give different results.

Pattern binding skips captured variables, ref aliases and sources written inside the branch.
The context disposal action requires local ownership. It skips aliases, transfers to fields,
arguments and captures. Supported uses include direct synchronous calls like `SaveChanges()`
and calls awaited as statements. Review any side effects inside the called methods.

Project settings, Razor markup, experimental reviews and decisions requiring domain knowledge
remain manual.

When adding a fix, update the provider's IDs, mark its catalog group with `canFix`, add an
analyzer-driven example and exercise unsupported cases. The tests compare the catalog, provider
IDs and examples, then compile and reanalyze the changed documents. The analyzer smoke test
also exercises packaged discovery and a repeat run with `dotnet format`.

## Terminal banner

The CLI validates banner options with the command arguments. Suppression happens before terminal
probing or drawing. Layout selection uses terminal columns and rows, and the renderer composes a
bitmap wordmark and a shield with a seven-node tree in memory. Both use the same height-to-width
ratio, with the shield width rounded to the closest odd column count. The wordmark expands
horizontally as cells get taller. Width is measured in cells before
ANSI foreground sequences are added. The renderer assumes single-column block characters and
keeps the terminal's current background. The version line uses the same normalized version as
`eastguard version`. When an update is available, the layout shortens the notice to fit the
remaining columns. Installed copies cache the latest stable version for the daily check.
Every banner compares it with the running version, so installing the update clears the notice.

- Classic Windows Console uses the Win32 font dimensions when the visible console window owns
  the screen buffer. ConPTY's hidden window has an unrelated host font.
  [GetCurrentConsoleFont](https://learn.microsoft.com/en-us/windows/console/getcurrentconsolefont) and
  [GetConsoleWindow](https://learn.microsoft.com/en-us/windows/console/getconsolewindow).
- In a Windows Terminal session, EastGuard uses the focused pane's pixel rectangles and the console
  grid to measure a cell. It reads geometry through UI Automation without reading terminal text and
  waits at most 120 ms for a matching viewport. If that path is unavailable, an empty Win32 input
  queue allows a single `ESC[16t` query. The 45 ms poll removes only a complete report made of
  synthetic key records at the front of the queue. Known virtual Sixel sizes and missing replies
  use an 8 × 21 pixel estimate. Partial, unrelated and late input stays in the queue. Windows ANSI
  I/O restores the original console modes afterward.
  [Terminal viewport rectangles](https://github.com/microsoft/terminal/blob/main/src/types/UiaTextRangeBase.cpp),
  [XTWINOPS](https://invisible-island.net/xterm/ctlseqs/ctlseqs.html),
  [Win32 nonblocking console input](https://learn.microsoft.com/en-us/windows/console/readconsoleinputex) and
  [Windows Terminal size reporting](https://github.com/microsoft/terminal/blob/main/src/terminal/adapter/adaptDispatch.cpp).
- Linux and macOS use `TIOCGWINSZ` through the .NET 10 native shim when the terminal supplies both
  pixel dimensions. Many PTYs omit them. On shared Unix input streams, reading a terminal reply could consume keystrokes, so
  cell-size queries are skipped. IDE terminals and other hosts without trustworthy pixel metrics
  use the fallback or the explicit aspect ratio.
  [.NET 10 native console shim](https://github.com/dotnet/runtime/blob/v10.0.0/src/native/libs/System.Native/pal_console.c),
  [Linux window-size ioctl](https://man7.org/linux/man-pages/man2/TIOCGWINSZ.2const.html),
  [macOS window-size ioctl](https://github.com/apple/darwin-xnu/blob/main/bsd/sys/ttycom.h) and
  [xterm.js terminal options](https://github.com/xtermjs/xterm.js/blob/master/typings/xterm-headless.d.ts).

Input redirection skips measurement. Output redirection suppresses the entire banner. A failed
probe or write is isolated from analysis and the command's exit status.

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
Razor markup has a separate limited scan. CSS and JavaScript remain outside the analysis.

## Rule catalog

[Rules.json](../src/EastGuard.Cli/Catalog/Rules.json) is the single maintained matrix and an embedded
resource. `rules --all --json` returns the complete view with defaults filled in. The [Swedish edition](https://github.com/East-Garden/ReadableCodeStandard/blob/main/sv/Standard.md)
governs meaning. `Verify-Standard.ps1` checks its SHA-256 and ordered groups of IDs. The 262 source
headings yield 264 catalog groups after two approved splits. The title translations are maintained
in English. The hash detects changes in the source, not translation errors.

| Field | Interpretation |
|---|---|
| ids, title | Canonical IDs and English summary of the relevant decision. |
| classification | A direct, P project-dependent, S review signal, M manual or other verification. |
| status | covered for the stated scope, partial for a subset, manual for human assessment, pending for unresolved choices. |
| scope, reviewOnly | Required input and whether findings always need review. |
| method, exceptions, limitations | Detection method, exemptions and boundaries. Future methods are proposals. |
| tests, canFix | Test support and fix availability. Actual results belong in the evaluation record. |
| checks, action | Stable EG IDs, messages, rationale and recommended next step. |

VAR-02 is a signal because replacing collection construction can change the concrete type or constructor
behavior. FMT-07 and FMT-09 own the trailing comma and blank line before return, respectively.
FMT-06 reviews initializer layout and FMT-08 checks adjacent control flow. Current technical classification gives 15 A, 23 P, 133 S
and 100 M. This assessment does not change the EastGarden Readable Code Standard.

### Boundaries

The 159 active IDs include narrow checks. Review signals based on identifier suffixes, attribute
names and call shapes can match unrelated frameworks. For example, an `ItemRepository` method
with `Add` and no direct save prompts a DB-05 review even when a helper completes the transaction.
The check does not trace the helper. Confirm ownership, framework identity, side effects and runtime
behavior before acting. Test-specific candidates generally need a recognized method attribute.
`ReviewTests.cs` contains paired examples for each new syntax check.

- VAR-01 compares bound types for single locals, including target-typed creation.
  Type equality alone cannot prove the replacement preserves behavior in all contexts. A local preference against
  `var` in any category downgrades findings to review. ASYNC-01 covers direct task forwarding.
  MET-03 inspects operations for instance references. Method group consumers still need review.
- FMT-01 checks multiline blocks and types. A local opening-brace preference other than `all`
  prompts review. FMT-02 checks statements under a standalone opening brace. FMT-08 skips
  intervening comments, directives and returns. STR-01 orders recognized categories per declaration.
- FMT-02, STR-08 and STR-10 run outside the syntax cache. STR-10 requires a supplied root namespace.
  NULL-04 samples the effective CS8602 policy and nullable context. ARK-01 reviews project names.
  Both count project variants and anchor findings at the start of the project file.
- The Razor scan recognizes simple opening tags and quoted attributes before `@code`. It skips
  underscore-prefixed files and masks HTML and Razor comments. It uses file pairing for BLZ-01,
  injection and lifecycle markers for BLZ-03, and typical role suffixes for BLZ-06. FORM-03,
  FORM-07, UI-01 and UI-05 inspect binding, submit conditions, wrapping and input identification.
  Scripts, literals and nested Razor syntax can confuse the scanner. A markup scan timeout marks
  the CLI run incomplete. The analyzer can display findings collected before the timeout.
- `checklist` keeps 100 manual IDs and 14 pending IDs outside automated coverage. Shared headings
  KF-03/11, KF-07/08, KF-09/10 and STR-04/05 need individual ID ownership. DB-02 needs persistence
  boundaries, NAM-05 Swedish Boolean naming scope, TYP-04 identifier conventions, DI-06 contract
  ownership, API-04 business folders and TEST-09 the assertion baseline.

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
  The Roslyn host supplies one compilation at a time, so the analyzer uses an exported snapshot
  of these evaluated edges and matches it by project path and target framework. Regenerate the
  snapshot when the graph inputs change. The evidence concerns project reachability.

### MET-04 argument classification

[SemanticChecks](../src/EastGuard.Analysis/Rules/SemanticChecks.cs) visits arguments in its existing
document traversal. [NestedCallCheck](../src/EastGuard.Analysis/Rules/NestedCallCheck.cs) unwraps
direct results before asking Roslyn for symbols. It inspects operations only for potential exemptions.
The two hosts share this decision, the diagnostic span and the catalog. No bound result enters
the syntax cache. The group is P. The per-check `reviewOnly` flag keeps EG0120 informational,
while EG0341 affects the EastGuard readability score. `syntaxReview` enables review on standalone files without
giving scoring credit for a semantic check.

[ProjectAssemblies](../src/EastGuard.Analysis/Rules/ProjectAssemblies.cs) collects the current assembly
and compilation references once per compilation. For compiler builds, the packaged props expose the
full output and reference assembly paths of resolved project references through a compiler-visible
property. Exact matches to PE references add the corresponding Roslyn assembly symbols. File-only
libraries without that evidence remain external. Missing build metadata can therefore leave a review.
No namespace, path prefix or organizational naming convention establishes ownership.

[NestedCallContracts](../src/EastGuard.Analysis/Rules/NestedCallContracts.cs) normalizes reduced
extension methods and constructed generics through their original definitions at the call site.
Contracts use declaring type, signature, assembly name and public key token. See the
[decision order and signatures](Usage.md#met-04-argument-calls). The test suite uses real xUnit
and FakeItEasy metadata and an unsigned imitation. The package smoke test checks a project reference.

Project additions could use the existing `.egconfig` transport with an exact assembly identity,
a documentation member ID including parameter types and generic arity, and a restricted context.
A name or namespace alone could silently approve unrelated overloads. The current reader only
supports naming settings and its precedence depends on a naming switch. No project override is
enabled for MET-04. Add verified contracts centrally with paired tests until both hosts can consume
and validate the same independent configuration.

### Method naming

The [naming checks](../src/EastGuard.Analysis/Rules/Naming) are shared by the CLI and the
Roslyn analyzer. The separate `experimental` catalog section defines EG0901–EG0903. These
suggestions have no standard coverage credit. Both hosts resolve the [opt-in setting](Usage.md#experimental-method-naming)
before running the checks. The CLI records each consulted configuration path, including missing
nearer files, for freshness checks. Environment changes require another analysis.

The checks examine reachable operations in the current semantic model after generated-file and
migration exclusions. They never cache bound operations. The first supported question wins.

1. A query may hide a write to externally visible state. Direct writes, a matching field increment
   or decrement and a narrow conditional assignment to a returned parameter member can qualify.
   The check skips commands returning `void`, `Task` or `ValueTask` and names that announce an
   effect, such as `GetOrCreateCode`. It can miss writes after a possible parameter replacement
   through `ref`, `out`, deconstruction or a captured function. A call alone cannot establish that
   data was saved. Nested receivers and methods returning a coalescing assignment directly can be missed.
2. A promised result may contradict all reachable returns. Examples include opposing framework
   operations, arithmetic steps and an identity ordering followed by array creation. The check
   skips names containing the word `Not` and recognizes bounds such as `ApplyMinimumPrice`.
   Changed inputs, transformed operands or sequences, nonidentity sort keys and explicit comparers
   can obscure the result, so the check skips these cases.
3. A generic name may hide an operation such as counting an array, selecting a lower bound,
   replacing characters or filtering a sequence. Domain-specific meanings still need human review.

Overrides, interface implementations, recognized callbacks, unsupported operations and methods
exceeding the analysis budget are skipped. The limits include 12 parameters and 24 tracked operations.
The identifier is the primary location. The CLI records evidence spans and Roslyn reports them as
additional locations. No source body or model is stored for the checks.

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
