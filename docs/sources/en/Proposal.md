# Roslyn tool proposal · 15 December 2026

[Initial matrix](Matrix.md) · [Standard](https://github.com/East-Garden/ReadableCodeStandard/blob/main/en/Standard.md) · [Swedish proposal](../sv/Verktygsforslag.md)

## Decision to consider

Start with a local .NET tool that reads a solution and reports stable rule IDs, paths, lines and explanations.
A team could reuse the C# checks in the IDE and build later. A local trial should require no changes to project
references, CI or the standard. Measure how often reported findings genuinely warrant edits. Incorrect
recommendations cost time even when analysis is fast.

## What could be checked?

This initial assessment predates the prototype. It counts each ID once across 262 headings. Chapter 38
guides interpretation. Classify the observable portion in handwritten C# and relevant project data.

| Class | IDs | Use |
|---|---:|---|
| A · Direct | 15 | The pattern has a definite outcome in a defined scope. |
| P · Project dependent | 22 | Declare roles, types, conventions or settings. Make missing configuration visible. |
| S · Signal | 134 | Show a candidate and a question for review. |
| M · Manual | 100 | Look at requirements, readability, behavior tests, user decisions or other evidence. |

Direct candidates are VAR-01, VAR-02, FL-02, LINQ-05 and ASYNC-01 for declarations, control blocks,
chaining and forwarding. DOK-07, FMT-01, FMT-08, FMT-09, STR-01 and STR-03 through STR-05 concern
directives, C# layout and ordering. CS-06 and CS-08 concern local functions and interface implementations.

NAM-05, NAM-08, BLZ-06, FMT-02, STR-08 and STR-10 depend on names, roles or folder exceptions.
DB-02, LINQ-06, DOM-05, TYP-02, TYP-04, TYP-05, DI-01, DI-06, DI-07, FEL-06, ARK-02 and API-03
need a map of layers and contracts. NULL-04 and TEST-08 through TEST-10 need a project baseline or test conventions.

## Agent workflow

These commands illustrate the original design. See the [README](../../../README.md) for available commands.

```powershell
standard analyze --solution Example.sln --profile roles.json --summary
standard show --run latest --rule CS-06 --limit 10
standard show --run latest --file OrderService.cs --context 3
standard analyze --solution Example.sln --changed --since HEAD
standard fix --run latest --rule FL-02 --dry-run
```

An illustrative summary might show 12 of 12 projects loaded, 663 files, three CS-06 violations,
37 FMT-03 review items and ARK-02 unassessed because the presentation role is missing.
Retrieve only relevant rows, including rule, observation, location, rationale and possible exception.
Machine output should use full paths. Multiple rules may report the same location.

## Design

1. Bind checks to versioned rule IDs, headings, scope, exceptions and tests. Allow several checks per rule.
   Detect changes to the original and request a fresh review.
2. Read effective settings and reuse matching diagnostics without duplicates. Consider IDE0011 for FL-02
   and IDE0161 for STR-03. Disabling IDE0039 leaves local functions legal, so CS-06 needs a dedicated check.
   CA2016 can inform ASYNC-02. ASYNC-05 also needs business requirements.
3. Inspect syntax for local functions, regions and interface bodies. Use symbols for identity, visibility
   and implemented interfaces, and operations for calls and arguments. Read the graph via MSBuildWorkspace
   and evaluated project settings. Check all selected target frameworks.
4. Keep roles, allowed dependencies, domain types, exceptions and test conventions in a project profile.
   Startup might register persistence while presentation must lack even transitive access. Mark missing roles,
   unresolved symbols, unloaded projects and unknown conditions as unassessed. Keep generated symbols
   available while excluding generated style. Report Razor markup and CSS coverage separately.
5. Share a loaded solution across checks. Store run ID, rule version, project, target, input fingerprints,
   diagnostics and coverage locally. Omit excerpts by default. Reuse unchanged syntax under identical parse
   settings. Revisit binding after changes to dependencies, global imports, generated code, references,
   profiles or rules. Handle adds, moves and deletes. Rerun affected projects when uncertain, compare
   periodically with full runs and flag stale results.
6. Offer compact text, filtered JSON and potentially SARIF. Count checked and missed projects. Separate new
   findings, existing findings and incomplete results. Only agreed, verified checks could later block builds.

## Acceptance examples

| Rule | Expected | Counterexamples |
|---|---|---|
| CS-06 | Local function, including static | Private method, lambda, comment or literal |
| CS-08 | Block, expression body or implemented accessor in an interface | Optional parameter without body, implementing class |
| FMT-03 | Long line for review with path and line | Avoid automatically rewriting text, URLs, raw strings and readable signatures |

Test identical names in different namespaces, CRLF and LF, conditional compilation, incomplete projects,
moves and contract changes in dependencies. Include both positive and negative cases for A and P.
Measure false alarms, missed cases and unassessed inputs against manually reviewed samples per check.
Measure response size and elapsed time on initial and repeated runs.

## First delivery

Start read-only with CS-06, CS-08, DOK-07, FL-02, STR-03 and FMT-03. Evaluate a reference sample,
then try LINQ-05, FMT-08/09 and one ARK-02 dependency case. Evaluate profile maintenance before expanding.

Develop fixes separately. Preview simple brace insertion where comments and directives cannot interfere.
Verify unchanged inputs, show the diff, build, test and require an empty second diff. Moving a local
function, changing async behavior or splitting a long string needs separate judgment.

## Technical references in the proposal

[Roslyn analyzers and fixes](https://learn.microsoft.com/en-us/dotnet/csharp/roslyn-sdk/tutorials/how-to-write-csharp-analyzer-code-fix) ·
[IDE0011](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/ide0011) ·
[IDE0161](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/ide0160-ide0161) ·
[IDE0039](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/ide0039) ·
[CA2016](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/ca2016)
