![EastGuard shield and wordmark](docs/assets/eastguard-logo.svg)

# EastGuard

EastGuard is a local C# code review tool for [Personal Coding Standard 1.0](docs/sources/en/Standard.md).
Run it on a file, project, or solution to see which rules were checked, where findings occurred, and
which decisions need a reviewer. Developers and coding agents can start with a short summary and
retrieve individual findings as needed.
Its optional Roslyn analyzer runs the same 159 active diagnostics as the CLI when the host supplies
the corresponding inputs.

## The philosophy

- **Keep the use case readable from top to bottom.** Prefer a direct flow and meaningful names.
  Allow simple repetition when decisions can evolve independently. Define a shared business rule
  once where it belongs.
- **Make responsibilities visible in code.** Use types and visibility to show who owns state,
  what can change, and where those changes are saved.
- **Use automation to support judgment.** EastGuard identifies concrete patterns and surfaces
  review questions. Rule explanations describe the rationale, exceptions, and limits of each check.

The [source archive](docs/sources/README.md) includes the English edition, the authoritative Swedish
original, the review checklist, and guidance for coding agents.

## Get started

On Windows x64, download `EastGuard.Cli.<version>.win-x64.exe` from
[GitHub Releases](https://github.com/East-Garden/EastGuard/releases) and run it directly. The
executable requires the .NET 10 x64 runtime. Install the .NET 10 SDK to analyze projects or solutions.

Install the .NET 10 SDK. Download the `EastGuard.Cli` package from
[GitHub Releases](https://github.com/East-Garden/EastGuard/releases) and place the `.nupkg` in a
`packages` directory under your working directory.

```sh
dotnet tool install EastGuard.Cli --tool-path ./tools --source ./packages
./tools/eastguard explain CS-06
```

On Windows, use `./tools/eastguard.exe`. The example explains the rule on local function declarations.

Then restore a **trusted** project or solution and review its results. Replace
`./App.slnx` with your own solution path. Project and solution analysis can execute build
logic and source generators.

```sh
dotnet restore ./App.slnx
./tools/eastguard analyze ./App.slnx --report ./artifacts/scan.html
./tools/eastguard show --kind review --limit 5
```

Open `./artifacts/scan.html` in a browser to explore the full scan offline. The summary shows
**EG alignment**, the percentage of scored checks without violations. Use `eastguard show --file-scores`
to see each analyzed file in the terminal. Review items have no penalty. See
[scoring and interactive reports](docs/Usage.md#eg-alignment-and-interactive-reports) for limits.

If you have the source checkout, try EastGuard directly from the repository root.

```sh
dotnet run --project src/EastGuard.Cli -- explain CS-06
```

## Experimental method naming

For restored C# projects and solutions, you can ask EastGuard to review method names against
their implementations. These three local Roslyn checks are off by default.

```sh
eastguard analyze ./App.slnx --experimental-naming
eastguard show --rule EXP-NAM-002
```

For example, `CurrentPage() => ++_page` changes the page while returning it. EastGuard asks
whether the query should change state and points to the field. The other two checks look for
contradictory results and generic names that hide a specific operation.

To enable the checks for a project, put this JSON in a file named `.egconfig` in its directory.

```json
{ "experimentalNaming": true }
```

You can also set `EASTGUARD_EXPERIMENTAL_NAMING=true` before starting the CLI or build.
Use `--no-experimental-naming` to turn them off for one CLI run.
See [configuration order and limitations](docs/Usage.md#experimental-method-naming).

## Update the CLI

Installed copies check GitHub Releases once a day during interactive use. EastGuard only
installs a release when you run `update`. Use the same executable you normally run.

```sh
eastguard --version
eastguard update --check
eastguard update
```

Set `EASTGUARD_NO_UPDATE_CHECK=1` to skip automatic checks. See the [update guide](docs/Usage.md#update-the-cli)
for the Windows handoff, offline use and JSON output. To move from a version without this command,
download the new executable or use `dotnet tool update EastGuard.Cli --tool-path ./tools --source ./packages`
with the downloaded package.

## Terminal banner

EastGuard shows a banner when standard output is an interactive terminal. It chooses the largest
layout that fits the terminal, leaving the last column free to avoid wrapping. The full layout
includes the shield, wordmark, description and attribution. Compact keeps the wordmark and
description and includes a smaller shield when space permits. Minimal shows the EastGuard name.
Terminals that report no usable dimensions or have fewer than 10 columns omit the banner.

```powershell
eastguard rules --banner-mode compact
eastguard rules --banner-aspect-ratio 2.2
eastguard rules --no-color
eastguard rules --no-banner
```

Use `--banner-mode auto|full|compact|minimal` to set the largest layout allowed.
`--banner-aspect-ratio` overrides detection with cell height divided by cell width. Use a
decimal number from 0.5 to 8. EastGuard can measure the focused Windows Terminal pane automatically.
If the pane cannot be measured and the terminal provides no physical cell dimensions, EastGuard
estimates an 8 × 21 pixel cell in Windows Terminal and a 9 × 20 pixel cell in other terminals.
The chosen ratio controls both the shield and the wordmark. For an optional session override,
set `EASTGUARD_BANNER_ASPECT_RATIO`. The command-line option takes precedence.

`--no-banner` and `--quiet` both suppress the startup banner while keeping the command's normal
output. EastGuard also omits it for redirected standard output, CI and `--json`. Set `NO_COLOR` or
pass `--no-color` for monochrome. The banner uses the terminal's existing background and supports
true color, 256 colors, 16 colors and a text-only ASCII fallback.

See [terminal implementation and host limits](docs/Architecture.md#terminal-banner).

## MET-04 argument calls

The CLI and analyzer distinguish project and asynchronous calls (EG0341) from uncertain cases
(EG0120). Verified technical values, conversions, test observations and FakeItEasy matchers can
pass without a diagnostic. See the [decision order and approved signatures](docs/Usage.md#met-04-argument-calls).

## IDE and build warnings

Use a C# host with Roslyn 4.8 or later. Download `EastGuard.Analyzers` from
[GitHub Releases](https://github.com/East-Garden/EastGuard/releases) or build the package locally
from this repository with the .NET 10 SDK.

```sh
dotnet pack src/EastGuard.Analysis -c Release -o artifacts/packages -p:Version=0.6.0
```

Add the folder containing the package as a NuGet source in the **consuming** solution.
For example, run `dotnet nuget add source /absolute/path/to/packages --name EastGuard`.
Add this item group inside the existing `Project` element in `Directory.Build.props` above your
C# projects, or in one `.csproj` for a single project. Match the version to your package.
With central package management, put the version in `Directory.Packages.props` instead.

```xml
<ItemGroup Condition="'$(MSBuildProjectExtension)' == '.csproj'">
  <PackageReference Include="EastGuard.Analyzers" Version="0.6.0" PrivateAssets="all" />
</ItemGroup>
```

Restore and open the solution. For example, `if (ok) return;` should show EG0004 at `if`.
Enable live analyzer diagnostics in the IDE. In Visual Studio, select **Entire solution**
for background analysis of closed files, or run `dotnet build` to check all included projects.
EG0001 through EG0010 and other violations default to warnings. New review diagnostics default to
suggestions. Projects treating warnings as errors may fail builds. Adjust severity in `.editorconfig`.

```ini
[*.cs]
dotnet_diagnostic.EG0006.severity = suggestion
dotnet_diagnostic.EG0003.severity = none
```

The analyzer checks the current C# document and project settings. It also checks `.razor` files
supplied by the Razor SDK or included as Roslyn additional files. The editor controls whether it
shows markup and project-level diagnostics inline or in its problems list.

ARK-02 (EG0011) needs a project role profile and the evaluated reference graph. After restoring
the solution, export the graph once with the CLI.

```sh
eastguard analyze App.slnx --profile roles.json --analyzer-graph App.eastguard.graph.xml --no-save
```

In `Directory.Build.props` next to the graph, add the following item group inside `Project`, then
reload the solution. A single graph can serve all its projects and target frameworks.

```xml
<ItemGroup>
  <AdditionalFiles Include="$(MSBuildThisFileDirectory)App.eastguard.graph.xml"
                   Condition="Exists('$(MSBuildThisFileDirectory)App.eastguard.graph.xml')" />
</ItemGroup>
```

Regenerate the graph when the roles, project paths, target frameworks, or evaluated project
references change. The graph contains absolute project paths and is local to the checkout.
Use the CLI for input completeness, reports and comparisons.

### IDE quick actions

The analyzer package includes C# quick actions for 61 diagnostics across 59 standard rules.
Place the caret on a finding and open **Quick Actions** (Ctrl+. in Visual Studio).
For example, select **Add braces** on the EG0004 warning above and preview the change.
Use `eastguard explain EG0004` or the `canFix` field in `eastguard rules --json` to check availability.
A supported rule can still require manual review for a particular occurrence.

| Action | Rules with supported cases |
|---|---|
| Format code, add braces and separate lines | FL-02, LINQ-05, FMT-01 through FMT-10 |
| Replace phase labels with whitespace and remove regions | TEST-11, DOK-02, DOK-07 |
| Rename symbols and files | DB-08, DB-09, NAM-03, NAM-04, NAM-07 through NAM-09, TEST-12, STR-08 |
| Organize members, namespaces and methods | MET-03, STR-01 through STR-03, STR-09, CS-06, CS-07 |
| Simplify expressions, calls and flow | MET-04, VAR-01, VAR-02, FL-03 through FL-05, LINQ-01, LINQ-02, NULL-01, NULL-02, CS-01, CS-09 |
| Review contracts, visibility and state | KF-12, LINQ-06, DOM-04, TYP-02, DI-07, FEL-06, NULL-03, ARK-03, BLZ-07 |
| Review guards, asynchronous work and disposal | FEL-04, ASYNC-01, ASYNC-02, ASYNC-04, EF-01 |
| Inherit matching documentation or document guarded throws | DOK-04, DOK-05 |

**Fix All** is available for the first two rows and converting a single namespace block to file
scope. Other actions require individual review. Check the preview and run your tests, especially
for changes to public APIs, serialization, exception timing, cancellation or resource lifetimes.
Renames can update references across the solution. External consumers and string-based lookups
may need separate changes. See [quick action limits](docs/Architecture.md#ide-quick-actions).

## Read the results

Start with the summary. A **violation** identifies a pattern within a check's documented scope.
A **review** asks you to inspect the code in context. Look at **coverage** to see which checks ran,
and resolve any incomplete analysis before relying on its counts. Use `checklist` for rules that
require human assessment or are awaiting a decision.

CLI analysis leaves source files unchanged. Add `--json` for automation or `--no-save` to analyze
without reading or writing local run history.

## Documentation

| If you want to… | Read |
| --- | --- |
| Analyze a single file, filter or compare findings, and use JSON | [CLI guide](docs/Usage.md) |
| Understand the rules, exceptions, and review checklist | [Source archive](docs/sources/README.md) |
| Build, test, package, or maintain EastGuard | [Development and releases](docs/Development.md) |
| Understand how checks work and what they cover | [Architecture](docs/Architecture.md) |
| See what has been measured and what's next | [Evaluation](docs/Evaluation.md) · [Roadmap](docs/Plan.md) |
