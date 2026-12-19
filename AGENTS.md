# EastGuard

**Use English throughout this project.** Write all code, identifiers, comments, test cases, diagnostics, CLI output,
rule descriptions, documentation, and project communications in English. Preserve canonical rule IDs and API names.
The [implementation history](docs/sources/README.md) includes Swedish material in `docs/sources/sv`.
The [standard](https://github.com/East-Garden/ReadableCodeStandard) is maintained separately.
Its Swedish edition governs interpretation. See [verification](docs/Development.md#build-and-verify).

EastGuard is a private, standalone tool. Use generic examples and synthetic test data only. Keep customer names,
internal paths, reference code, and analysis results outside the project. Use anonymous aggregates for benchmarks.

## Git workflow

- For requested work, agents may create branches, commit and push to the matching branch on
  `origin` without asking again. Inspect the working tree and fetch the target branch first.
  Preserve unrelated edits and stage only files or hunks belonging to the task.
- Start new work from the latest `origin/main` unless the task targets another base. Continue
  on the existing task branch when appropriate. Use a short English kebab-case name:
  - `feature/<description>` for features, maintenance, documentation and CI changes.
  - `bugfix/<description>` for ordinary defects.
  - `hotfix/<description>` for urgent fixes to a released version.
- Open a pull request to the target branch when the work is ready. Summarize the change,
  verification results, skipped checks and any compatibility impact. Leave merging to the
  maintainer unless explicitly requested. Do not push directly to `main`, force-push,
  delete remote branches, create release tags or publish releases without explicit approval.
- Use [Conventional Commits 1.0.0](https://www.conventionalcommits.org/en/v1.0.0/):
  `type(optional-scope): imperative summary`. Use English, keep each commit focused and
  choose the type by intent, e.g. `feat`, `fix`, `docs`, `test`, `refactor`, `perf`, `build`, `ci` or `chore`.
  Mark breaking changes with `!` before the colon or a `BREAKING CHANGE:` footer.
  Examples: `ci: verify and package the CLI`, `fix(cli): handle missing project files`.
- Never commit secrets, local analysis history, generated packages or build output.

## Development and verification

- Follow the EastGarden Readable Code Standard 1.0 and the global instructions. Inspect local requirements and Git status.
  Preserve work in progress. Never change the meaning of the standard.
- Start with the [plan](docs/Plan.md), [architecture](docs/Architecture.md), and [README](README.md).
  The [rule catalog](src/EastGuard.Cli/Catalog/Rules.json) drives the CLI and the coverage matrix.
- Keep Roslyn checks independent of MSBuild, storage, and the CLI. Reuse only pure syntax observations.
  Rebind symbols, apply current project preferences and verify loading on each analysis. Exit 2 on incomplete input.
- Keep released diagnostic IDs stable. Document limits. Cover both positive and negative cases with xUnit.
  Run the Release tests,
  `tests/Verify-Sources.ps1` (includes `Verify-Standard.ps1`), self-analysis and the packaged smoke test
  `tests/Verify-Tool.ps1` after packing. Record any skipped verification.
- Load only trusted projects. MSBuild may write in the target directory. Use an isolated copy for full evaluation
  of a read-only reference, or analyze individual files with `--no-save`. Do not modify the original.
  Automatic fixes and external publication are outside the pilot.
