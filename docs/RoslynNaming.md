# Roslyn naming results after the precision changes

**Keep the changes opt-in.** On 564 independently labeled synthetic methods the selected rules
found 114 of 153 issues, up from 30. They removed all 12 false reviews, added none and kept every
correct primary review. On the 144 previously inspected methods they found 55 of 72, up from 37,
and removed the one false review. No finite test establishes zero risk on other code.

| Rule | Historical before → after | Independent before → after | Recommendation |
|---|---:|---:|---|
| EXP-NAM-001 · contradictory result | 2 → 14 of 24 | 4 → 39 of 55 | Review for a wider opt-in pilot. Independent recall barely cleared 70% and the older set remains below it. |
| EXP-NAM-002 · concealed write | 21 → 23 of 24 | 16 → 32 of 48 | Keep narrow. Independent recall of 66.7% falls short despite strong historical results. |
| EXP-NAM-003 · vague name | 14 → 18 of 24 | 10 → 43 of 50 | Keep manual outside the experiment. Synthetic success warrants another independent review of domain names and callbacks. |

These are separate decisions. The [plan in PR #15](https://github.com/East-Garden/EastGuard/pull/15)
requires 90% precision, 70% recall, 20 actual and 20 predicted positives per rule and less than two
seconds of added warm p95 for wider consideration. Only 001 and 003 meet the independent quality
thresholds. No rule is promoted. The default experiment still runs `roslyn`. The released rules,
standard, history, packages and release gates are unchanged. Hosted inference stays deferred.

## Before and after

Each row counts one primary label per method. Precision and recall show percentages and method-level
95% Wilson intervals. FP/100 divides false reviews by all scored methods in that split. An incorrect
primary label counts against both rules. Skips and abstentions on positives count as misses.

| Split and rule | Runner | TP | FP | FN | Precision % (95% CI) | Recall % (95% CI) | FP/100 |
|---|---|---:|---:|---:|---|---|---:|
| Historical · all | Before | 37 | 1 | 35 | 97.4 (86.5–99.5) | 51.4 (40.1–62.6) | 0.69 |
| Historical · 001 | Before | 2 | 0 | 22 | 100.0 (34.2–100.0) | 8.3 (2.3–25.8) | 0.00 |
| Historical · 002 | Before | 21 | 0 | 3 | 100.0 (84.5–100.0) | 87.5 (69.0–95.7) | 0.00 |
| Historical · 003 | Before | 14 | 1 | 10 | 93.3 (70.2–98.8) | 58.3 (38.8–75.5) | 0.69 |
| Historical · all | Selected | 55 | 0 | 17 | 100.0 (93.5–100.0) | 76.4 (65.4–84.7) | 0.00 |
| Historical · 001 | Selected | 14 | 0 | 10 | 100.0 (78.5–100.0) | 58.3 (38.8–75.5) | 0.00 |
| Historical · 002 | Selected | 23 | 0 | 1 | 100.0 (85.7–100.0) | 95.8 (79.8–99.3) | 0.00 |
| Historical · 003 | Selected | 18 | 0 | 6 | 100.0 (82.4–100.0) | 75.0 (55.1–88.0) | 0.00 |
| Independent · all | Before | 30 | 12 | 123 | 71.4 (56.4–82.8) | 19.6 (14.1–26.6) | 2.13 |
| Independent · 001 | Before | 4 | 0 | 51 | 100.0 (51.0–100.0) | 7.3 (2.9–17.3) | 0.00 |
| Independent · 002 | Before | 16 | 0 | 32 | 100.0 (80.6–100.0) | 33.3 (21.7–47.5) | 0.00 |
| Independent · 003 | Before | 10 | 12 | 40 | 45.5 (26.9–65.3) | 20.0 (11.2–33.0) | 2.13 |
| Independent · all | Selected | 114 | 0 | 39 | 100.0 (96.7–100.0) | 74.5 (67.1–80.8) | 0.00 |
| Independent · 001 | Selected | 39 | 0 | 16 | 100.0 (91.0–100.0) | 70.9 (57.9–81.2) | 0.00 |
| Independent · 002 | Selected | 32 | 0 | 16 | 100.0 (89.3–100.0) | 66.7 (52.5–78.3) | 0.00 |
| Independent · 003 | Selected | 43 | 0 | 7 | 100.0 (91.8–100.0) | 86.0 (73.8–93.0) | 0.00 |

All false reviews were vague-name reviews. The independent set had 411 clear methods.
Accuracy rose from 76.1% to 93.1% there and from 75.0% to 88.2% on the historical regression set.
No primary label switched to a competing review. The selected runner had zero evidence mismatches
and zero abstentions. Two independent contract methods were excluded and scored as clear.
Six of the 13 unresolved cases received an unchanged review. None count in the rates.
Neither runner produced a DB-08 overlap or duplicate lookup advice on these sets. Missing-value
contracts remain out of scope. Full MSBuild and compiler-only outcomes agreed for both sets and runners.

| Other split | Scored | Unresolved | Issues found before → after | False before → after | Remaining misses |
|---|---:|---:|---:|---:|---:|
| Development | 144 | 6 | 44 → 44 of 72 | 0 → 0 | 28 |
| Calibration | 72 | 3 | 17 → 18 of 36 | 0 → 0 | 18 |
| Mostly clear | 46 | 2 | 2 → 2 of 3 | 0 → 0 | 1 |
| Discussed controls | 31 | 0 | 0 → 4 of 9 | 0 → 0 | 5 |

On the mostly-clear split, precision was 100% (34.2–100), recall 66.7% (20.8–93.9) and false
reviews per 100 were zero both times. Contradiction precision is undefined with no predictions.
For controls, baseline precision and vague-name recall are undefined. In every split, a rate
with an empty denominator is `null` in the JSON. Do not pool these splits or count the smoke subset twice.

## Which changes earned their place?

The [original comparison](ExperimentalNaming.md) used PR #12 at `b693fbc`. Integration on
`511cd19` reproduced every historical baseline decision and fixture digest before rule changes.
The [new key](../experiments/fixtures/naming-fresh/README.md) was frozen at `b4cb0fc`.
A second agent labeled the synthetic cases without the first key or predictions.
Nine discussed families (31 methods) became controls. Of 577 remaining methods in 175 families,
564 had matching labels. The 13 disagreements stay unresolved. The author and reviewer were agents,
and related methods can share a shape. Wilson intervals ignore that dependence.

The table compares each frozen candidate at `4e08a6b` with baseline. H and F denote additional
correct primary labels on historical and independent methods. Each independent gain in an individual
row came from a distinct family within that row. There were no lost correct labels or new false reviews
for any candidate in any split. Zero evidence mismatches were required as well as a fresh gain.
V0 instead had to remove the known error without losing a valid review.

| Trial | H | F | Decision and evidence |
|---|---:|---:|---|
| W1 | 1 | 8 | Keep. Follow a uniquely defined capture back to a reachable `??=` on the same returned member of an unreassigned reference parameter. |
| W2 · Current | 1 | 8 | Keep. A parameterless query directly returns a change to the matching instance field. |
| W2 · Preview | 0 | 9 | Evaluation only. Nine first members matched but the frozen keys lacked anchors for the second member. The editor guard also protected the historical example. |
| C1 · Sets | 1 | 0 | Evaluation only. The exact union promise had no fresh gain. |
| C1 · Aggregate | 2 | 0 | Evaluation only. The exact average and sum promises had no fresh gain. |
| C1 · Take | 1 | 3 | Keep. Taking a page conflicts with a direct LINQ skip. |
| C1 · Paths | 2 | 6 | Keep. File name versus extension and extension versus directory. |
| C1 · Trig | 2 | 4 | Keep. Opposite Math or MathF function on an unchanged argument. |
| C1 · Trim | 2 | 6 | Keep. The built-in string operation removes the other edge. |
| C2 · SkipArray | 1 | 2 | Keep. A bound LINQ take directly precedes array creation. |
| C2 · OrderArray | 1 | 4 | Keep. Opposite ordering, identity key and default comparer before array creation. |
| C3 · Step | 2 | 6 | Keep. Built-in integer step by exactly one in the opposite direction. |
| C3 · Sign | 1 | 0 | Evaluation only. The five additional sign cases were all in discussed controls. |
| C3 · Parity | 1 | 4 | Keep. The odd predicate directly tests a zero remainder modulo two. |
| V0 | 0 | 0 | Keep. Removed one historical false review and 12 independent ones in six families for scalar work calculations. |
| V1 · Length | 1 | 9 | Keep. Built-in array length on a named input member. |
| V1 · LowerBound | 1 | 7 | Keep. A built-in comparison selects the greater of two stable arguments. |
| V2 · Replace | 1 | 7 | Keep. Direct string replacement under a generic input name. |
| V2 · Filter | 1 | 10 | Keep. A returned LINQ filter under a generic list name. |

Grouped runs independently gained H/F of 1/8 (W1), 1/17 (W2), 10/19 (C1), 2/6 (C2), 4/10 (C3),
2/16 (V1) and 2/17 (V2). C1 plus C2 gained 12/25, including 2/6 beyond C1 alone.
All candidates together gained 22/93 with nine evidence mismatches. **The selected combination
at `2d58ac5` gained 18/84 with zero mismatches.** Historical gains spanned seven contradiction,
two write and four vague-name families. Independent gains spanned 35, 16 and 33 families respectively.
The only other gains were one vague name on calibration and four writes on controls.
Do not use these results to retune patterns and claim another independent test. Reserve new families.

## What still escapes review?

- **Results.** Ten historical misses include conversions, lookup contracts, rounding, implicit set
  promises and the unsupported trials. The 16 independent misses include subject-qualified names,
  arithmetic outside the supported numeric shapes and additional sequence nouns. The analyzer rejects
  transformed inputs, custom comparers, user lookalikes, incidental calls and mixed returns.
- **Writes.** One historical preview and 16 independent writes remain. Twelve independent previews
  and four expression-bodied conditional assignments lack a selected match. A persistence call alone,
  a copied struct, a lazy cache or a nested receiver is insufficient evidence.
- **Names.** Six historical domain or framework verbs and seven independent cases remain. These
  include floating-point lower bounds, other string transformations and an incidental-name guard.
  Preserve contract exclusions and named processors. Avoid extending the denylist from these examples.

[Bound extraction](../experiments/EastGuard.Naming/Roslyn/BoundPatterns.cs) runs only on current,
complete, non-truncated methods. New facts and spans stay outside the syntax cache and provider input.
The same local decision drives support, explanation and response checks. All reachable results must
agree for contradictions. Each refinement site must match a decisive token in the key. For wrappers,
the inner operation is checked independently of the outer span. The original scorer retains its
substring check for comparability. Evidence anchors are a partial check, even with exact-span tests.
The original Laya prompts, filter and UniXcoder inputs remain unchanged.

## Repeated CPU comparison

All controls repeated the original 147 case outcomes, including the three unresolved methods.
Only Roslyn entered the independent comparison. The table shows binary historical results and
milliseconds on the same Windows CPU host as the [initial measurements](ExperimentalNaming.md#measured-cost).

| Provider | TP / FP / FN | Cold median | Warm median / p95 | Added p95 | Peak MiB |
|---|---:|---:|---:|---:|---:|
| Workspace | — | 3652 | 1117 / 1385 | 0 | 238.7 |
| Roslyn before | 37 / 1 / 35 | 3856 | 1164 / 1390 | 5 | 246.5 |
| Roslyn selected | 55 / 0 / 17 | 3761 | 1167 / 1427 | 42 | 243.9 |
| Laya joint | 1 / 0 / 71 | 11930 | 5408 / 7019 | 5634 | 1203.6 |
| Laya filtered | 1 / 0 / 71 | 9110 | 2585 / 3040 | 1655 | 1230.7 |
| Laya independent | 6 / 0 / 66 | 14995 | 8815 / 10064 | 8679 | 1205.9 |
| UniXcoder | 45 / 25 / 27 | 15040 | 3571 / 3999 | 2613 | 242.3 and 1304.7 worker |

Three cold process launches and 20 warm one-name edits each used 100 methods, full rebinding and
freshness checks. Added p95 subtracts the workspace percentile. The selected runner added 41.8 ms
versus the workspace and 36.5 ms versus old Roslyn. Its median extraction was 10.8 ms versus 7.2 ms
before. Scoring took 0.29 ms versus 0.24 ms. The repeated workload exercises the original mix of
operations. It does not estimate the cost of a workload dominated by the new patterns.

Peak working sets include the separate 10 and 1,000 method launches and exclude build hosts.
The interpreter peak was measured separately. Do not sum independent peaks. Roslyn cost series ran
sequentially. Model runs on the shared machine overlapped other work. One interrupted independent
Laya series was discarded and repeated after freshness validation detected a changed workspace.
The same pinned models and inputs ran locally on the integrated baseline. Filtered Laya met the
timing budget this time but found one issue. UniXcoder supplied binary flags only and flagged 25
clear methods. Neither supports expanding model use.

## Reproduction

Use a fresh ignored directory, PowerShell 7 and the [pinned setup](ExperimentalNaming.md#explicit-cpu-setup).
The Roslyn comparisons require no model. Preparation restores the synthetic projects from local sources.
Use only trusted workspaces.

```powershell
$root = 'artifacts/precision'
$dll = 'experiments/EastGuard.Naming/bin/Release/net10.0/EastGuard.Naming.dll'
dotnet build experiments/EastGuard.Naming -c Release
dotnet test tests/EastGuard.Naming.Tests -c Release
dotnet $dll prepare --out $root
./scripts/Compare-Naming.ps1 -Root $root
$paired = ./scripts/Summarize-Roslyn.ps1 -Root $root
$paired | Where-Object { $_.variant -eq 'selected' }
dotnet $dll evaluate $root --split fresh --provider roslyn-next --json
dotnet $dll evaluate $root --split test --provider roslyn-next --changes C1,C2 --compiler-only --json
dotnet $dll analyze "$root/Demo/Demo.csproj" --provider roslyn-next
$arms = 'none','roslyn','roslyn-next'
./scripts/Measure-Naming.ps1 -Root $root -Providers $arms -Stage quality -CompilerOnly
./scripts/Measure-Naming.ps1 -Root $root -Providers $arms -Stage cost
./scripts/Summarize-Naming.ps1 -Root $root -Providers $arms -CompilerOnly
```

Only `evaluate` accepts `--changes`. Names are case-sensitive. Use the groups above, individual
[flags](../experiments/EastGuard.Naming/Roslyn/Refinement.cs), or `All`. The comparison script
checks both manifests. The [original](../experiments/fixtures/naming/README.md) digest is
`96cd2dae85eeb505439591ce60491ed6b4410e9bc7520b768975c41f7d4596d7` and the independent digest is
`0f024e51054fef64581fa4465f307bc44dde307bd8fe6728b0317e8caa11f9a0`.
The summary checks case identities and rule totals, then writes `comparisons/changes.csv`
with paired events by family and `comparisons/summary.json` with anonymous counts and intervals.
Keep raw output local. A missing comparison or incomplete workspace fails the run.

For model controls follow the linked CPU setup, then add `laya`, `hybrid`, `independent` and
`unixcoder` to the provider list in both measurement commands and the summary. Run costs sequentially.
The quality runs used a network-restricted process with compiler-only binding. The fixture loader
alone does not enforce network restrictions.

Verification passed 513 Release tests and 188 model-free experiment tests with the opt-in CPU test
skipped. The SDK build passed 190 experiment tests including both CPU variants. Source and standard
checks passed against the archived original. Self-analysis completed with zero violations and 527
reviews. Local 0.10.0 CLI and analyzer packages passed both smoke tests. No release was published.
