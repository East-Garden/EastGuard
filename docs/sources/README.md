# EastGuard implementation history

The [EastGarden Readable Code Standard](https://github.com/East-Garden/ReadableCodeStandard)
defines the rules. See the [formal specification](https://github.com/East-Garden/ReadableCodeStandard/blob/main/SPECIFICATION.md)
for requirements and the [guide](https://github.com/East-Garden/ReadableCodeStandard/blob/main/en/Standard.md)
for examples. The [live catalog](../../src/EastGuard.Cli/Catalog/Rules.json) records what EastGuard checks.

The proposal and matrix describe the initial design on 15 December 2026. Their commands and classifications are historical.

| Material | English | Swedish |
|---|---|---|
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

## Verification

Follow the [development guide](../Development.md#build-and-verify) to check the source hash,
rule order, matrices and checklist counts. Review the wording of translations manually.
