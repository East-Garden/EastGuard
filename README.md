![EastGuard shield and wordmark](docs/assets/eastguard-logo.svg)

# EastGuard

EastGuard is a local C# code review tool for [EastGarden Readable Code Standard 1.0](https://github.com/East-Garden/ReadableCodeStandard).
Run it on a file, project, or solution to see which rules were checked, where findings occurred, and
which decisions need a reviewer. Developers and coding agents can start with a short summary and
retrieve individual findings as needed. [Install the agent skill](#install-the-agent-skill)
to use the standard and CLI across projects.
Its optional Roslyn analyzer runs the same 159 active diagnostics as the CLI when the host supplies
the corresponding inputs.

## License

The [EastGuard Community License 1.0](LICENSE) makes the source available for personal use,
internal business use and ordinary paid client work at no charge. You can use EastGuard in CI
for a product you sell or to review a client's code. Your code keeps its own license.

You can share original or modified versions for free with credit to the project and a copy
of the license. Publishing your changes or contributing them back is voluntary.

Selling EastGuard, bundling it with a paid product or offering its functionality as a paid
service requires a separate written agreement. Contact [East Garden](mailto:info@eastgarden.se)
before you start. This restriction places EastGuard outside the
[Open Source Definition](https://opensource.org/osd).

The [coding standard](https://github.com/East-Garden/ReadableCodeStandard) has its own
[CC BY-SA 4.0 license](https://creativecommons.org/licenses/by-sa/4.0/).

## The philosophy

- **Keep the use case readable from top to bottom.** Prefer a direct flow and meaningful names.
  Allow simple repetition when decisions can evolve independently. Define a shared business rule
  once where it belongs.
- **Make responsibilities visible in code.** Use types and visibility to show who owns state,
  what can change, and where those changes are saved.
- **Use automation to support judgment.** EastGuard identifies concrete patterns and surfaces
  review questions. Rule explanations describe the rationale, exceptions, and limits of each check.

Read the [practical guide](https://github.com/East-Garden/ReadableCodeStandard/blob/main/en/Standard.md)
for examples or the [formal specification](https://github.com/East-Garden/ReadableCodeStandard/blob/main/SPECIFICATION.md)
for requirements. Use the same rule IDs with `eastguard explain` and the
[review checklist](https://github.com/East-Garden/ReadableCodeStandard/blob/main/en/Review.md).

## Get started

### Install the CLI globally

Use the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and curl in PowerShell 7,
Bash or Zsh. In Windows PowerShell 5.1, replace `curl` with `curl.exe`.

**Run this in a trusted folder without a project file**, such as your home folder.
If the folder contains a `.csproj`, `dotnet run -` can start that project instead of the installer.

```sh
curl -fsSL https://raw.githubusercontent.com/East-Garden/EastGuard/1d098609c68c50776b2b1789277e5322fdfd5cc4/scripts/Install.cs | dotnet run -
```

This runs the [pinned installer](https://github.com/East-Garden/EastGuard/blob/1d098609c68c50776b2b1789277e5322fdfd5cc4/scripts/Install.cs)
with the SDK. It downloads the latest stable CLI from GitHub Releases, verifies its SHA-256 digest
and runs `dotnet tool install --global` for your account. You can use `eastguard` across projects.
If the shell cannot find it, reopen the terminal and check your [tools path](docs/Usage.md#installation-options).

### Try a review

```sh
eastguard --version
eastguard explain MET-04
eastguard analyze ./Example.cs --no-save
```

Replace `Example.cs` with a C# file. For a quick check without installation, try the
[browser checker](https://east.garden/standard/check/). For the Windows x64 executable or a manual
package install, see [installation options](docs/Usage.md#installation-options).

For a full scan, restore a **trusted** project or solution and review its results. Replace
`./App.slnx` with your own solution path. Project and solution analysis can execute build
logic and source generators.

```sh
dotnet restore ./App.slnx
eastguard analyze ./App.slnx
eastguard show --kind review --limit 5
```

With no path, EastGuard looks in the current folder for one `.sln` or `.slnx`, then one `.csproj` if there is no solution.
Pass a path to choose among multiple matches. In a terminal, EastGuard opens the interactive HTML report
in your browser when analysis finishes. Use `--no-open` to skip the browser, `--report ./artifacts/scan.html`
to choose a destination, or `--text` for terminal output only.

The **EastGuard readability score** is the percentage of scored checks without violations.
Use `eastguard show --file-scores`
to see each analyzed file in the terminal. Review items have no penalty. See
[scoring and interactive reports](docs/Usage.md#eastguard-readability-score-and-interactive-reports) for limits.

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

## Install the agent skill

The [EastGuard skill](skills/eastguard/SKILL.md) works across C# and .NET repositories.
It includes all 271 rule IDs, the English specification and the review checklist.
An agent can use these offline without installing any tools or changing the project.

For Codex, send this prompt once per agent environment.

```text
Use $skill-installer to install https://github.com/East-Garden/EastGuard/tree/main/skills/eastguard
```

In the next turn, try `Use $eastguard to review the current diff and explain any MET-04 findings.`
For other agents that support SKILL.md, copy the complete `skills/eastguard` folder into the
agent's user skills directory.

For offline scans, download `EastGuard.Skill.<version>.zip` from the
[latest release](https://github.com/East-Garden/EastGuard/releases/latest) and extract
the included `eastguard` folder into the skills directory instead. For Codex this defaults to
`~/.codex/skills`. Check that `eastguard/SKILL.md` sits directly under that directory.

The skill can use the [global CLI](#install-the-cli-globally). With Python 3 and the .NET 10 SDK, its
`scripts/install_cli.py` helper can also install a private copy under `~/.eastguard/tools`.
The ZIP includes the matching CLI package. The GitHub folder install downloads a pinned release
on first setup. Both paths verify the package's SHA-256 digest before installation.

## Update the CLI

The startup banner shows the CLI version. Installed copies check GitHub Releases once a day
during interactive use and show newer versions in the banner until you update. EastGuard only
installs a release when you run `update`. Use the same executable you normally run.

```sh
eastguard --version
eastguard update --check
eastguard update
```

Set `EASTGUARD_NO_UPDATE_CHECK=1` to skip automatic checks. See the [update guide](docs/Usage.md#update-the-cli)
for the Windows handoff, offline use and JSON output. For older versions, follow the
[manual installation instructions](docs/Usage.md#installation-options).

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
| Understand the rules, exceptions, and review checklist | [EastGarden Readable Code Standard](https://github.com/East-Garden/ReadableCodeStandard) |
| Build, test, package, or maintain EastGuard | [Development and releases](docs/Development.md) |
| Understand how checks work and what they cover | [Architecture](docs/Architecture.md) |
| See what has been measured and what's next | [Evaluation](docs/Evaluation.md) · [Roadmap](docs/Plan.md) |

## Contribute

[Help improve EastGuard](CONTRIBUTING.md) by sharing a small example of a missed or unexpected
warning, adding a test or reviewing a fix. To change the rule itself,
[propose a change to the standard](https://github.com/East-Garden/ReadableCodeStandard/issues/new)
with the rule ID and an example.
