![EastGuard shield and wordmark](docs/assets/eastguard-logo.svg)

# EastGuard

EastGuard is a local C# code review tool for [Personal Coding Standard 1.0](docs/sources/en/Standard.md).
Run it on a file, project, or solution to see which rules were checked, where findings occurred, and
which decisions need a reviewer. Developers and coding agents can start with a short summary and
retrieve individual findings as needed.
Its optional analyzer reports EG0001 through EG0010 in C# editors and builds.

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
./tools/eastguard analyze ./App.slnx
./tools/eastguard show --kind review --limit 5
```

If you have the source checkout, try EastGuard directly from the repository root.

```sh
dotnet run --project src/EastGuard.Cli -- explain CS-06
```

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
EG0001 through EG0010 default to warnings, including the line length guideline and local style
conflicts. Projects treating warnings as errors may fail builds. Adjust severity in `.editorconfig`.

```ini
[*.cs]
dotnet_diagnostic.EG0006.severity = suggestion
dotnet_diagnostic.EG0003.severity = none
```

The analyzer uses the current document and compilation. It writes no history. Use the CLI for
project graph checks (ARK-02 / EG0011), completeness checks, reports and comparisons.

## Read the results

Start with the summary. A **violation** identifies a pattern within a check's documented scope.
A **review** asks you to inspect the code in context. Look at **coverage** to see which checks ran,
and resolve any incomplete analysis before relying on its counts. Use `checklist` for rules that
require human assessment or are awaiting a decision.

EastGuard leaves source files unchanged. Add `--json` for automation or `--no-save` to analyze
without reading or writing local run history.

## Documentation

| If you want to… | Read |
| --- | --- |
| Analyze a single file, filter or compare findings, and use JSON | [CLI guide](docs/Usage.md) |
| Understand the rules, exceptions, and review checklist | [Source archive](docs/sources/README.md) |
| Build, test, package, or maintain EastGuard | [Development and releases](docs/Development.md) |
| Understand how checks work and what they cover | [Architecture](docs/Architecture.md) |
| See what has been measured and what's next | [Evaluation](docs/Evaluation.md) · [Roadmap](docs/Plan.md) |
