# Implementation plan and handoff

The project began with an empty working directory. It has no database, schema changes or deployment steps.
The first two iterations are local releases. See the [README](../README.md) to get started, the
[CLI guide](Usage.md) for commands, the
[architecture](Architecture.md) for decisions and the [evaluation](Evaluation.md) for measurements and limits.
The [source archive](sources/README.md) pairs English and Swedish editions of the rule materials,
initial design and feasibility assessment. It includes a Swedish snapshot of this plan at 0.2.0.

## Completed

| Milestone | Outcome | Verification |
|---|---|---|
| 0.1 · Catalog and engine | Six syntax rules and a semantic subset of LINQ-05. | Tests for real syntax, binding and exceptions. |
| 0.1 · Workspace and CLI | File, project, sln and slnx support. Coverage, explanations and incomplete status. | Multi-target loading, changed references, failed restore and missing project checks. |
| 0.1 · History and packaging | Versioned JSON, filters, count comparisons, stale detection and local tool packaging. | Queries without MSBuild, added and removed documents, corrupt history, full versus reused output. |
| 0.2 · English project | English code, CLI, catalog, tests, instructions and documentation. | Original SHA and all 271 canonical IDs verified. |
| 0.2 · Calibration | Full reference evaluation, matched source generator support, project suppressors and deterministic syntax keys. | Repeat runs, manual review, independent candidate checks, synthetic fixtures and a packaged CLI. |
| 0.2 · Rule extensions | FMT-07, FMT-09 and an opt-in project-level ARK-02 check. Paired migration exclusion. | Tests for exclusions, separate IDs, switches, graph reachability and missing roles. |
| IDE integration | Roslyn analyzer package for every active CLI diagnostic, including Razor, project settings and an optional project graph snapshot. | Analyzer driver tests and a multi-project package smoke test. |

## MET-04

The approved 18 December amendment adds shared argument classification, a project reference
check in the packaged analyzer smoke test and paired CLI and analyzer cases. See
[diagnostic behavior](Usage.md#met-04-argument-calls) and [ownership](Architecture.md#met-04-argument-classification).

## IDE quick actions

The analyzer package ships [quick actions](../README.md#ide-quick-actions) for selected C# findings.
Layout actions support Fix All. Review each semantic change separately. The CLI reports availability.

## Analysis expansion on this branch

Added 147 rule IDs with partial checks. The CLI separates manual review and pending decisions
from measured coverage. See [boundaries](Architecture.md#boundaries) for the remaining choices.
The original reference evaluation predates this expansion. Precision on external workloads is unknown.

## Experimental method naming

Three [opt-in Roslyn reviews](Usage.md#experimental-method-naming) examine concealed writes,
contradictory results and vague method names. They share the existing project binding and
reporting paths. Keep the checks outside standard coverage and validate more domain-specific
counterexamples before considering wider use.

## Next milestones

1. **Measure larger workloads.** Keep paired fresh and reused runs, including compiler, generator, and
   query costs. Reproduce the results on other solutions and SDK versions. Avoid performance claims
   from a single workload. Prefer short queries over repeated project loading during reviews.
2. **Improve review quality.** Obtain additional independently labeled cases, including counterexamples
   in ordinary application files. Calibrate FMT-03 usefulness. Investigate directive trivia, mixed generated
   files, role mapping across solution configurations, and unsupported LINQ chain shapes.
3. **Compare individual findings.** Account for moves, line shifts, additions and removals. Check diffs
   against full runs after changing a dependency or project setting. Only then add Git-based selection.
4. **Consider integrations.** Prioritize an agent workflow and evaluate JSONL for large exports or SARIF
   for build reporting. Require measured precision and explicit handling of incomplete results before
   proposing a CI gate. Verify live warnings in individual IDE versions. Consider a
   persistent service only if measured latency justifies workspace isolation and invalidation complexity.
5. **Extend quick actions.** Verify previews across IDE versions. Require unchanged input, reviewable diffs,
   preserved comments and directives, successful builds and tests, and an empty second diff.

## Verification checklist

- Run `tests/Verify-Sources.ps1` to check the archived standard and both language editions offline.
- Run `tests/Verify-Standard.ps1` against the installed 1.0 standard. Review the original if its hash changes.
- Restore, build and test in Release. Pack the tool into `artifacts/packages` and run `tests/Verify-Tool.ps1`
  with PowerShell 7. The script creates an isolated directory under `artifacts/verification`.
- Pack the analyzer and run `tests/Verify-Analyzer.ps1 -Version <package-version>`.
- Inspect an installed tool's output on EastGuard.slnx. ARK-02 requires a meaningful profile.
- For reference validation, use an authorized, private copy outside this working tree. Verify the original
  input hashes and Git status, keep only anonymized aggregates in this project, and dispose of the copy.
- Check every updated document link. Keep the personal notes summary aligned with released behavior.
  Never publish a package, change the standard or commit changes without explicit direction.
