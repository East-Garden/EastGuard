# EastGuard source documents

Use the standard to decide what a rule means. Use the [live catalog](../../src/EastGuard.Cli/Catalog/Rules.json)
to see what EastGuard checks today. The proposal and initial matrix describe the starting point on
15 December 2026. Their example commands and classifications are historical.

| Material | English | Swedish |
|---|---|---|
| Personal Coding Standard 1.0 | [All 38 chapters](en/Standard.md) | [Approved original](sv/Personlig-kodstandard.md) |
| Agent guidance | [Working guide](en/AgentGuide.md) | [Original instructions](sv/AGENTS.md) |
| Review | [Checklist](en/Review.md) | [Checklist](sv/Kodgranskningschecklista.md) |
| Companion example | [API client](en/ApiClientExample.md) | [API client](sv/ApiKlientExempel.cs) |
| Formatting settings | [Project EditorConfig](../../.editorconfig) | [Original template](sv/.editorconfig) |
| Initial design | [Proposal](en/Proposal.md) | [Proposal](sv/Verktygsforslag.md) |
| Initial feasibility | [Rule matrix](en/Matrix.md) | [Rule matrix](sv/Regelmatris.md) |
| Delivery | [Current plan](../Plan.md) | [Plan at 0.2.0](sv/Plan.md) |

The [architecture](../Architecture.md) explains how to add a check. The [evaluation](../Evaluation.md)
records the measured results. Follow the [project instructions](../../AGENTS.md) when working on EastGuard.

## From the proposal to the current checks

The proposal asked for a local read-only tool that gives developers and agents a small summary,
then lets them retrieve individual findings without loading the solution again. The pilot also had
to surface incomplete analysis and keep judgment calls separate from violations. A saved run records
which checks ran and how much input they covered. Use `eastguard explain FMT-07` to inspect one check.

The two original matrices have 262 rows and 271 IDs. EastGuard split two headings into separate
entries, giving 264 groups. Initial totals by class stayed the same because two changes offset each other.

| ID | Initial assessment | EastGuard decision |
|---|---|---|
| VAR-02 | Direct | Review. Changing collection syntax can affect concrete type or constructor behavior. |
| FMT-06 / FMT-07 | Review together | Initializer layout stays a review question. A trailing comma is directly observable under FMT-07. |
| FMT-08 / FMT-09 | Direct together | FMT-08 covers surrounding spacing. FMT-09 checks a return after another statement inside explicit braces. |

These are implementation decisions. The approved standard still governs meaning. A classification describes
feasibility. Check the catalog's implementation status and the run's coverage before relying on a result.

## MET-04 amendment · 18 December 2026

The approved amendment to version 1.0 affects only MET-04. The original matrix column retains S
for the historical assessment. The amended row records P in the live catalog. The current
classification totals are 15 A, 23 P, 133 S and 100 M. The earlier texts remain in Git history.
See the [current exceptions and diagnostic boundaries](../Usage.md#met-04-argument-calls).

## Provenance and verification

The Swedish standard, working instructions, checklist, template and API example are byte-preserving copies
of the installed 1.0 release. The Swedish proposal and matrix use repository links. Private reference names
and a private link were removed from the proposal. The English editions retain the rule IDs and condense
examples and rationale. Consult the approved original when interpreting an exception.

The source folder is a snapshot. There is no automatic synchronization with the installed standard or
the notes vault. Review source changes before updating translations or the catalog. Only the English
[implementation plan](../Plan.md) tracks ongoing work.

From the project root in PowerShell 7, run the following offline checks.

```powershell
./tests/Verify-Sources.ps1
```

The check validates the pinned standard against the catalog and compares chapter numbers, rule groups,
initial classifications and checklist counts. It cannot determine whether a translation preserves meaning.
Run `./tests/Verify-Standard.ps1` separately to check the installed standard for changes.
