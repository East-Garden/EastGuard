![EastGuard shield and wordmark](docs/assets/eastguard-logo.svg)

# EastGuard

EastGuard is a local C# code review tool for [Personal Coding Standard 1.0](docs/sources/en/Standard.md).
Run it on a file, project, or solution to see which rules were checked, where findings occurred, and
which decisions need a reviewer. Developers and coding agents can start with a short summary and
retrieve individual findings as needed.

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
