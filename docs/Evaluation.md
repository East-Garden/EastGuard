# Full-solution evaluation · 2026-12-16

## Results

The installed 0.2.0 tool completed analysis of 12 restored C# projects with all ten supported rules
enabled. It reported **18 violations and 180 review items**. All 18 violations matched the agreed
definitions on inspection. The sample is too narrow to estimate overall precision or recall.

| Check | Result | Independent evidence |
|---|---:|---|
| STR-03 | 12 violations | All 12 reported declarations were global types. A separate source scan found the same number of files with global types. |
| LINQ-05 | 6 violations | Inspected all six reported pairs. Each contained adjacent LINQ methods on the same line. |
| FMT-03 | 180 review items | Independent line measurement matched all 186 baseline rows. Six belonged to subsequently excluded migrations. |
| FMT-07 | 0 | All 80 baseline text candidates were outside initializer scope. There were 52 array rank specifiers, 27 enum separators and one switch expression. |
| FMT-09 | 0 | Three potential matches were unbraced switch sections. Explicit braces are required by the agreed interpretation. |
| ARK-02 | 0 | One presentation project variant was assessed using an explicit role map. Separate graph fixtures demonstrate prohibited paths. |
| CS-06, CS-08, DOK-07, FL-02 | 0 | Positive and negative fixtures and the seeded trial exercise the checks. No natural positive cases were available for a precision estimate. |

A systematic sample of 20 baseline long lines included string literals, a compiler directive, signatures,
assertions and chained calls. Length alone does not determine whether a change would help. No confirmed
style errors were inferred from that sample.

## Method and isolation

A private snapshot outside the project contained all 946 working-tree C# files, all 12 project files,
70 Razor inputs, and the relevant solution, build, style and scoped CSS inputs. It included uncommitted
work. Project loading produced 987 file-backed document entries, including 40 intermediate documents and
one additional package-provided file. Of these, 110 were classified as generated. The baseline analyzed
877 documents with 84,327 physical lines. Excluding 68 paired migration files left 809 eligible documents
with 76,074 physical lines.

Packages were restored from the local cache. Application settings were omitted and empty JSON was supplied
only in the copy where build output copy targets required it. After this adjustment the reference Debug
build had zero errors and nine BL0006 warnings. No application, database, external service, or reference
test suite was started. All 1,072 original input checksums and the original Git status were unchanged.
This project retains only anonymous aggregate measurements.

The first pilot attempt returned incomplete. The SDK's Razor compiler referenced Roslyn 5.9, while the
pilot hosted 5.0. Compiler warnings promoted to errors also surfaced before project suppressors ran.
After aligning versions and applying suppressors, the seven-rule baseline loaded all projects without
issues. This baseline predates the new formatting and graph checks.

All 68 block-namespace matches were corroborated by a separate source scan and had corresponding
migration designer files. The approved policy excludes the paired migrations from style checks while
retaining their symbols. These 68 observations are reported separately from the validated violations.
The difference from 86 to 18 is a scope change. No reference code was fixed.

## Measurements

Windows x64, SDK 10.0.403. Each measurement used a new CLI process. Three pairs alternated `--full`
and normal analysis against the same snapshot. Three further queries used `show --rule LINQ-05 --limit 3 --json`.
Wall time includes process startup and output. Memory is the sampled peak working set of the primary
process, excluding child build hosts. The machine was not dedicated to benchmarking.

| Seven-rule baseline | Samples in milliseconds | Median | Sampled peak MiB |
|---|---|---:|---:|
| Full | 26,140 / 24,861 / 29,408 | 26,140 | 1,198–1,318 |
| Repeated | 26,611 / 27,220 / 24,828 | 26,611 | 1,273–1,304 |
| Saved query | 471 / 457 / 499 | 471 | 43–48 |

All six diagnostic lists matched. Two repeated runs hit only 737 of 877 syntax entries.
An isolated regression test reproduced the miss with equivalent parser options in a different order.
Symbols and feature keys now use deterministic ordering. After that fix, the following expanded runs
also had identical file results, including the cache keys, and identical diagnostics.

| Expanded scope | Wall ms | Load ms | Compile ms | Document checks ms | Validate ms | Reused |
|---|---:|---:|---:|---:|---:|---:|
| Full | 28,657 | 4,329 | 19,512 | 2,467 | 1,435 | 0 |
| Repeat 1 | 26,629 | 4,555 | 17,606 | 1,952 | 1,644 | 809 |
| Repeat 2 | 25,113 | 4,063 | 16,766 | 1,876 | 1,534 | 809 |

The phase timers exclude overhead such as input hashing, process startup and saving. The three
expanded saved queries took 426, 442 and 412 ms. The summary was about 4.7 kB, the three-result
response about 7 kB, and the snapshot about 906 kB. Compilation dominates. Syntax reuse by itself
has no established end-to-end speedup. Avoid reanalysis when a historical query answers the question.

## Positive controls and release verification

A single synthetic file added only to the isolated copy triggered the expected eight violations and
one long-line review across nine EG IDs. All 809 unchanged document results were reused for syntax.
Unrelated findings remained identical. The unmodified snapshot was also checked with the installed package.

Release build completed with zero errors and zero warnings. All 156 xUnit tests passed. The packaged
smoke test covers sln and slnx files, two target variants, semantic rebinding, earlier-dated file
additions, deleted inputs, changed role maps, missing restores and projects, Razor generation,
warning suppression and exact formatting IDs. Self-analysis covered 28 eligible documents and nine
rules with zero findings. No application architecture profile was assigned to the tool itself.

Open limits include unsupported SDK versions, mixed generated files, natural positives for additional
rules, finding identity across edits and comparative performance on other project graphs.
