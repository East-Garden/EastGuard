# EastGuard

**Use English throughout this project.** Write all code, identifiers, comments, test cases, diagnostics, CLI output,
rule descriptions, documentation, and project communications in English. Preserve canonical rule IDs and API names.
The [source archive](docs/sources/README.md) includes Swedish source documents alongside English editions.
Keep this language exception confined to `docs/sources/sv`. The external standard remains authoritative
in its original language. Run `tests/Verify-Sources.ps1` after updating the archive.

EastGuard is a private, standalone tool. Use generic examples and synthetic test data only. Keep customer names,
internal paths, reference code, and analysis results outside the project. Use anonymous aggregates for benchmarks.

- Follow personal C# standard 1.0 and the global instructions. Inspect local requirements and Git status.
  Preserve work in progress. Never change the meaning of the standard. Commit only on request.
- Start with the [plan](docs/Plan.md), [architecture](docs/Architecture.md), and [README](README.md).
  The [rule catalog](src/EastGuard.Cli/Catalog/Rules.json) drives the CLI and the coverage matrix.
- Keep Roslyn checks independent of MSBuild, storage, and the CLI. Reuse only pure syntax observations.
  Rebind symbols, apply current project preferences and verify loading on each analysis. Exit 2 on incomplete input.
- Keep released diagnostic IDs stable. Document limits. Cover both positive and negative cases with xUnit.
  Run the Release tests, `tests/Verify-Standard.ps1`, self-analysis and the packaged smoke test
  `tests/Verify-Tool.ps1` after packing. Record any skipped verification.
- Load only trusted projects. MSBuild may write in the target directory. Use an isolated copy for full evaluation
  of a read-only reference, or analyze individual files with `--no-save`. Do not modify the original.
  Automatic fixes and external publication are outside the pilot.
