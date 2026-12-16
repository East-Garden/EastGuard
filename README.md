# EastGuard

![EastGuard shield and wordmark](docs/assets/eastguard-logo.svg)

EastGuard is a local .NET tool for checking C# against Personal Coding Standard 1.0.
Its optional analyzer reports EG0001 through EG0010 in C# editors and builds. The CLI includes
158 diagnostics across 157 rule IDs. Start with a summary, inspect selected findings,
and look up the reasoning and exceptions only when needed. The catalog tracks all 271 IDs.
The remaining 100 manual rules and 14 IDs awaiting decisions are available through `checklist`.
A partial check detects specific patterns. Passing it cannot establish full compliance.

See the [English and Swedish source documents](docs/sources/README.md) for the standard, review checklist,
original proposal and initial rule matrix. The [implementation plan](docs/Plan.md) tracks ongoing work.

## IDE and build warnings

Use a C# host with Roslyn 4.8 or later. Download `EastGuard.Analyzers` from the private release
or build the package locally from this repository with the .NET 10 SDK.

```sh
dotnet pack src/EastGuard.Analysis -c Release -o artifacts/packages -p:Version=0.4.0
```

Add the folder containing the package as a NuGet source in the **consuming** solution.
For example, run `dotnet nuget add source /absolute/path/to/packages --name EastGuard`.
Add this item group inside the existing `Project` element in `Directory.Build.props` above your
C# projects, or in one `.csproj` for a single project. Match the version to your package.
With central package management, put the version in `Directory.Packages.props` instead.

```xml
<ItemGroup Condition="'$(MSBuildProjectExtension)' == '.csproj'">
  <PackageReference Include="EastGuard.Analyzers" Version="0.4.0" PrivateAssets="all" />
</ItemGroup>
```

Restore and open the solution. For example, `if (ok) return;` should show EG0004 at `if`.
Enable live analyzer diagnostics in the IDE. In Visual Studio, select **Entire solution**
for background analysis of closed files, or run `dotnet build` to check all included projects.
EG0001 through EG0010 default to warnings, including the line length guideline and local style
conflicts. Projects treating warnings as errors may fail builds. Adjust severity in `.editorconfig`.

```ini
[*.cs]
dotnet_diagnostic.EG0006.severity = suggestion
dotnet_diagnostic.EG0003.severity = none
```

The analyzer uses the current document and compilation. It writes no history. Use the CLI for
project graph checks (ARK-02 / EG0011), completeness checks, reports and comparisons.

## CLI quick start

Use .NET 10 SDK. Development and packaging were verified on Windows with SDK 10.0.403.
Use a full Git checkout with tags. From the repository root in PowerShell 7, run the following commands.

```powershell
$version = (./scripts/Get-PackageVersion.ps1).Version
dotnet restore EastGuard.slnx
dotnet build EastGuard.slnx -c Release --no-restore -p:Version=$version
dotnet test EastGuard.slnx -c Release --no-build
dotnet pack src/EastGuard.Cli -c Release -o artifacts/packages --no-restore -p:Version=$version
dotnet tool install EastGuard.Cli --tool-path ./artifacts/tools --source ./artifacts/packages
$eg = (Resolve-Path ./artifacts/tools/eastguard.exe).Path
& $eg analyze EastGuard.slnx
& $eg show --rule CS-06 --limit 5
```

If the tool is already installed locally, substitute `dotnet tool update` for `dotnet tool install`.
On Unix use the executable without the `.exe` suffix. To run directly from source,
use `dotnet run --project src/EastGuard.Cli -- analyze EastGuard.slnx`.

**Only load trusted projects.** EastGuard does not edit source files or apply fixes. MSBuild design-time
targets may write intermediate files under `obj`. Build logic, generators and diagnostic suppressors can
execute project code. For a strict read-only reference, use a separate restored copy or run a single
`.cs` file with `--no-save`. Restore the target separately with its own SDK and package sources.

## Common workflows

```powershell
& $eg analyze ./Example.cs --no-save
& $eg analyze ./App.csproj --full
& $eg analyze ./App.sln --json
& $eg show --run latest --kind review --limit 10
& $eg show --project Core --file Service.cs --symbol Read --offset 0 --limit 5 --json
& $eg show --rule EG0002
& $eg explain CS-08
& $eg analyze ./OrderForm.razor --no-save
& $eg checklist
& $eg checklist --rule TEST-01 --json
& $eg rules
& $eg rules --all --json
```

`analyze` accepts a single path. For `.csproj`, `.sln` and `.slnx` it loads the restored C# projects
and their references. Standalone `.cs` analysis uses Roslyn's default parse settings and applicable
`.editorconfig` files. It lacks project symbols, type binding, symbol names, migration pairing,
semantic checks (LINQ-05, MET-03, VAR-01 and ASYNC-01), STR-10 and project checks.
Conditional compilation can therefore select different branches.

Use `analyze` on a standalone `.razor` file for seven limited markup checks. Workspace analysis also
inspects Razor files supplied as additional documents. This increases the reported document count.
The lightweight markup scanner handles simple start tags before the first inline code section.
It cannot validate complex Razor expressions, component semantics or the rendered DOM.

`show` searches a saved run. File, project and symbol filters use case-insensitive substring matching.
Rule and diagnostic filters use exact IDs. The default limit is 20. Offsets start at zero. Lines and
columns start at one and use physical UTF-16 positions. Each project and target variant is counted
separately. Different diagnostics can refer to the same location.

```powershell
$before = & $eg analyze ./App.slnx --json | ConvertFrom-Json
# Make the intended code change, then analyze again.
$after = & $eg analyze ./App.slnx --json | ConvertFrom-Json
& $eg compare $before.id --run $after.id
```

`compare` reports count differences for complete runs with the same target, profile and engine.
Equal counts can hide different findings. Use `show --run` on each run to inspect individual results.

## Optional project roles

Map each project file in the loaded graph to a role in a local JSON file. Paths are relative to that file.
Use `application` for implementations whose repositories must be inaccessible to presentation.
Assign `other` to public contracts, libraries and unrelated projects. Keep startup and presentation separate.

```json
{
  "projects": {
    "src/Views/Views.csproj": "presentation",
    "src/Services/Services.csproj": "application",
    "src/Contracts/Contracts.csproj": "other",
    "src/Host/Host.csproj": "startup"
  }
}
```

```powershell
& $eg analyze ./App.slnx --profile ./roles.json
& $eg show --rule ARK-02
```

ARK-02 reports direct and transitive paths from presentation to application. No profile leaves the check
unassessed. An incomplete map fails the run. A project-level finding uses the project file at 1,1 with
length zero as an anchor. The message shows one shortest path for each reachable destination.

## Interpreting results

| Field or status | Meaning |
|---|---|
| `violation` | A confirmed pattern within the documented scope of the check. |
| `review` | A judgment call, including long lines or conflicting local style. |
| `notes` | Relevant context and limits. |
| `coverage` | Checked documents or project variants per rule. Zero means the rule was not checked. |
| `ruleChecked` | Whether the requested rule ran anywhere in the saved analysis. Null when unspecified or the engine changed. |
| `complete=false` or exit 2 | Incomplete input or command failure. Check `issues` or standard error before drawing conclusions. |

Exit 0 means the command succeeded, including runs with findings. Exit 130 means cancellation.
Check `complete`, `target`, `scope` and `freshness` together. A historical query may exit 0 even when
its source has changed. `stale` and `engineChanged` require a new run. `unreadable` means some
inputs could not be verified. `knownInputsOnly` means known files and project inventories match.
External conditions can still have changed. `unchanged` applies to a standalone file. `new` identifies
a newly computed result.

Paired EF migration files are excluded from workspace style checks and counted in `excludedMigrations`.
They remain in the compilation. FMT-07 covers trailing commas in initializer-like constructs.
FMT-09 checks a return after another statement only inside explicit braces. An unbraced switch
section is exempt. FMT-06 reviews multiple assignments on one line. FMT-08 checks spacing next to control structures.

Use `checklist` for a Markdown task list or `checklist --json` for structured items. A manual item
requires human judgment. A pending item describes an unresolved configuration or rule ownership
decision. Neither counts as checked. See [check boundaries and pending decisions](docs/Architecture.md#boundaries).

For agents, `analyze --json` returns counts, coverage and phase timings. `show --json` adds a page of
`findings`. `violations` and `reviews` cover the whole run. `matched` is the filtered count before paging.
Use `explain <id> --json` for guidance and `rules --all --json` for the full matrix.

## Local history

Runs are saved under local application data in `EastGuard/<working-directory hash>`.
Use `--store <directory>` on analyze, show and compare to select an explicit history.
`latest` refers to the last saved attempt in that directory, including failed analyses.
Keep this directory private. Results include paths, symbol names, hashes and technical error messages.
Source excerpts are not intentionally saved. Runs remain until removed. Use only trusted stores.

`--full` bypasses reuse. `--no-save` bypasses all history access. If a run is corrupt,
`analyze --full` can create a new one. See the [architecture](docs/Architecture.md),
[validation results](docs/Evaluation.md) and [implementation plan](docs/Plan.md).

## GitHub Actions

The [EastGuard workflow](.github/workflows/eastguard.yml) runs on pull requests to `main`, pushes to
`main` and manual dispatches. It uses Ubuntu and the latest stable .NET 10 SDK. It verifies the archived
standard and translations, builds and tests Release, analyzes the solution, packs the CLI and analyzer and runs both
package smoke tests. Incomplete analysis and violations fail the build. Reviews are informational.
Self-analysis uses no roles profile, so ARK-02 is covered separately by the packaged test.

## Versioning and releases

The [version script](scripts/Get-PackageVersion.ps1) reads all commits since the highest stable
`vMAJOR.MINOR.PATCH` tag reachable from HEAD. Before the first tag, it uses the original version
`0.2.0` from `Directory.Build.props` and the full history. The largest applicable bump wins once.

| Conventional Commit | Bump | Example from 0.2.0 |
| --- | --- | --- |
| `feat!:`, `fix(cli)!:` or a `BREAKING CHANGE:` / `BREAKING-CHANGE:` footer | Major | 1.0.0 |
| `feat:` or `feat(scope):` | Minor | 0.3.0 |
| `fix:` or `perf:`, with optional scope | Patch | 0.2.1 |
| Other changes such as `docs:`, `ci:` or `test:` without breaking changes | None | 0.2.0 |

Use a Conventional Commit title when squash merging. Only commits retained in Git history count.
Fetch tags before local packaging. The build and pack commands above pass the calculated version
to MSBuild. Without this override, local builds use the original version.

Pull requests verify the proposed version. Successful pushes and manual runs on private `main`
retain a ZIP artifact for 14 days (subject to repository policy). If the version increased and the
commit is still the tip of `main`, a separate job creates a GitHub Release with generated notes,
tags that commit and attaches both tested packages. The job uses the built-in token with
`contents: write`. Reserve stable version tags for this workflow. A full rerun after publication
sees the tag and skips the release. No packages are pushed to a registry.

Download the CLI `.nupkg` from **Releases** or extract the ZIP from **Actions → EastGuard → Artifacts**
into an empty directory. Install from that directory with the .NET 10 SDK:

```sh
dotnet tool install EastGuard.Cli --tool-path ./tools --source .
```
