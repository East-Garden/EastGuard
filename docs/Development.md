# Development and releases

Read the [project instructions](../AGENTS.md) for the Git workflow and verification requirements.
The [architecture guide](Architecture.md#adding-a-check) describes how to add or change a check.

## Build and verify

Use the .NET 10 SDK, PowerShell 7 and a full Git checkout with tags. The agent skill scripts also
use Python 3. Run these commands from the repository root. For source verification, clone the standard
once alongside EastGuard.
CI checks out the same revision in `artifacts/standard`.

```powershell
git clone https://github.com/East-Garden/ReadableCodeStandard.git ../ReadableCodeStandard
git -C ../ReadableCodeStandard checkout --detach e116562fb12c8200048db0e34089590147654122
```

Source checks run offline after checkout. For another location, pass `-StandardRoot <path>` to
`Verify-Sources.ps1`. The script checks chapter and rule order, matrix classifications, checklist counts
and the Swedish source hash. Review changes in meaning before updating the workflow pin, this revision
and the catalog hash.

```powershell
git fetch --tags
./tests/Verify-Sources.ps1
$version = (./scripts/Get-PackageVersion.ps1).Version
dotnet restore EastGuard.slnx
dotnet build EastGuard.slnx -c Release --no-restore -p:Version=$version
dotnet test EastGuard.slnx -c Release --no-build
dotnet run --project src/EastGuard.Cli -c Release --no-build -- analyze EastGuard.slnx --no-save
./scripts/Pack-Cli.ps1 -Version $version
./tests/Verify-Tool.ps1 -Version $version
python -I scripts/pack_skill.py $version
python -I tests/verify_skill.py $version
dotnet pack src/EastGuard.Analysis -c Release --no-build -o artifacts/packages -p:Version=$version
./tests/Verify-Analyzer.ps1 -Version $version
```

`./scripts/Pack-Cli.ps1` calculates the version from Git when you omit `-Version`. It builds
`artifacts/packages/EastGuard.Cli.<version>.nupkg` and
`artifacts/windows/EastGuard.Cli.<version>.win-x64.exe`. Use `-Distribution Tool` or
`-Distribution Windows` for one format. CI checks the embedded version and update support
of each packaged CLI with `--version --json`. Keep both filenames aligned with the
[release client](../src/EastGuard.Cli/Updates/GitHubReleaseClient.cs). It matches the stable
release tag, exact asset name and GitHub's SHA-256 digest.

The [global installer](../scripts/Install.cs) is a standalone .NET 10 file-based app. The
[public command](../README.md#install-the-cli-globally) pins its source while selecting the
latest stable GitHub release at runtime. To test a change, pipe the source into `dotnet run -`
from an empty directory in a disposable user profile. Verify `dotnet tool list --global` and `eastguard --version`.
Check that a damaged package fails digest verification before installation. Update the installer
revision in the EastGuard README, standard README and website together when changing that file.

To try a local build independently of the global tool, install it with
`dotnet tool install EastGuard.Cli --tool-path ./artifacts/tools --source ./artifacts/packages`.
Use `dotnet tool update` for an existing installation. To use a package from GitHub Actions,
extract the workflow artifact into an empty directory and point `--source` to that directory.

## Agent skill

Install the [skill](../README.md#install-the-agent-skill) directly from source or distribute
`artifacts/packages/EastGuard.Skill.<version>.zip`. The archive contains one `eastguard` folder.
Packing includes the local CLI package and writes its version and digest only inside the ZIP.
The smoke test checks rejection of a damaged package, offline installation, reuse and a saved finding
in a temporary user profile. The Python scripts use only the standard library.

When updating the standard pin, update the source links in [Sync-Skill.ps1](../scripts/Sync-Skill.ps1)
and [SKILL.md](../skills/eastguard/SKILL.md). After reviewing upstream changes, run
`./scripts/Sync-Skill.ps1 -StandardRoot ../ReadableCodeStandard` to refresh both English references
and the EastGuard license. Source verification checks these copies, allowing for line endings
and the standalone links.

To update the direct install, copy the stable CLI package version and its GitHub release SHA-256
digest into [cli.json](../skills/eastguard/assets/cli.json). Test the helper in a fresh user profile.
Keep the pin on an available release so a source install works before the next release ships.

## Browser checks

The [browser checker](https://east.garden/standard/check/) runs the standalone syntax, review and
document checks in a Web Worker. It uses default settings and treats calls without type information
as review candidates. Pasted code has no file name, so STR-08 is skipped. Syntax errors, generated
files and empty input receive no score. The limit is 100,000 UTF-16 code units.

The optional WebAssembly project stays outside the solution so ordinary builds only need the SDK.
To test the published runtime, use the .NET 10 SDK and Node.js 24 from the repository root.

```sh
dotnet workload install wasm-tools
dotnet publish src/EastGuard.Browser -c Release -o artifacts/checker
node tests/Verify-Browser.mjs
```

The site hosts the JavaScript and WebAssembly files from `artifacts/checker/wwwroot/_framework`
together. The CLI, analyzer packages and release process do not depend on these files.

## Continuous integration

The [EastGuard workflow](../.github/workflows/eastguard.yml) runs on pull requests to `main`, pushes
to `main`, and manual dispatches. On Ubuntu with .NET 10, it verifies the pinned standard, builds and
tests Release, analyzes the solution, packs the CLI and analyzer, and runs both packaged smoke tests. Incomplete
self-analysis or violations fail the workflow. Review findings are informational. The packaged
smoke test covers ARK-02 with a roles profile. A Windows runner publishes the single-file x64 CLI
and verifies that the executable can explain a rule and analyze the solution on its own.

## Versioning

The [version script](../scripts/Get-PackageVersion.ps1) reads commits since the highest stable
`vMAJOR.MINOR.PATCH` tag reachable from HEAD. Before the first tag, it uses the base version from
`Directory.Build.props` and reads the full history. The largest applicable bump wins once.

| Conventional Commit | Bump |
| --- | --- |
| `feat!:`, `fix(cli)!:`, or a `BREAKING CHANGE:` / `BREAKING-CHANGE:` footer | Major |
| `feat:` or `feat(scope):` | Minor |
| `fix:` or `perf:`, with optional scope | Patch |
| Other changes such as `docs:`, `ci:`, or `test:` without breaking changes | None |

Use a Conventional Commit title for squash merges. Only commits retained in Git history count.
Pass the calculated version to MSBuild when building or packing for delivery. Local builds
without that override use the base version.

## Package delivery

Pull requests verify the proposed version. Successful pushes and manual runs on `main`
keep the tested packages and Windows executable as Actions artifacts for 14 days, subject to
repository policy.
When the version increases and the commit is still at the tip of `main`, the release job tags
that commit and attaches both tested `.nupkg` files, the agent skill ZIP and `EastGuard.Cli.<version>.win-x64.exe` to a
GitHub Release with generated notes. Reserve stable tags for this workflow. A rerun after publication
sees the tag and skips the release.
GitHub Releases and Actions artifacts are the package delivery channels.
