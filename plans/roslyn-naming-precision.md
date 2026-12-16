# Improving recall in the three Roslyn naming checks

**Start with concealed writes, then contradictions, then vague names.** Add a pattern only when
the bound code supports a precise question about the name.
For vague names, fix the existing false alarm before widening coverage. Keep the three checks opt-in.

This is a follow-up to the [local experiment](local-semantic-naming.md). The implementation under
review in [PR #12](https://github.com/East-Garden/EastGuard/pull/12) is a prerequisite for the work
below. The [measured baseline][results] at `b693fbc` scored 144 synthetic methods after excluding
three ambiguous cases. Each rule had 24 positives. The other 72 methods were clear.

| Rule | Caught | Missed | False alarms | Precision | Recall | First change |
| --- | ---: | ---: | ---: | ---: | ---: | --- |
| EXP-NAM-002 | 21 | 3 | 0 | 100% | 87.5% | Recover direct conditional writes |
| EXP-NAM-001 | 2 | 22 | 0 | 100% | 8.3% | Match incompatible framework operations |
| EXP-NAM-003 | 14 | 10 | 1 | 93.3% | 58.3% | Protect meaningful names before adding evidence |

**What counts as success?** Find additional issues without a single new false review on the
comparison sets. Removing one false alarm cannot offset adding another. No finite test can guarantee
zero false positives on unseen projects. Where intent is uncertain, leave the question to a person.

The groups below account for all 35 misses. Investigate 23 (3 writes, 16 contradictions and 4 vague
names) and defer 12. These counts describe the scope of the investigation. The actual gain is unknown.
Use the inspected test set for regression only from now on. All examples are synthetic.

## EXP-NAM-002 — Concealed writes

**Goal.** Recover three different misses while keeping the distinction between changing a caller's
state and changing a local value. Implement and measure each change separately.

### W1. Recover a conditional write to a caller's member (one miss)

`GetTrackingCode(Shipment shipment)` assigns `shipment.Code ??= Guid.NewGuid().ToString()` and
returns that member. In a Roslyn 5.9 probe the operation tree identified the property. The control-flow
graph represented the write through a temporary reference called a flow capture. The [extractor][facts]
recognizes direct targets and loses the captured one.

1. Reproduce the failure in an extraction test. Starting from the reachable assignment, resolve the
   `IFlowCaptureReferenceOperation` via its capture ID. Check the original `ICoalesceAssignmentOperation`
   at that syntax site. Require a unique definition, an unambiguous receiver and the same member
   symbol. Stop on merged, cyclic or unknown captures.
2. Initially accept only a direct property or field of an unreassigned reference parameter that the
   query also returns. Reuse receiver and incidental-write checks. Deduplicate the lowered write.
   Cite the original target span. Ask “GetTrackingCode may assign Shipment.Code when it is missing.
   Should a query initialize the shipment?” Do not claim that a write always runs or reaches storage.
3. Protect local `??=`, copied structs, reassigned parameters, private lazy caches, nested receivers,
   `GenerateTrackingCode`, `GetOrCreateCode` and `GetOrAdd`. Check command wording before firing.
   A call to `UpdateAsync` without a visible write remains insufficient.

### W2. Recognize two constrained query shapes (two misses)

Avoid adding `Current` or `Preview` to the general query list. Both occur in clear methods too.

| Candidate | Required evidence | Keep quiet |
| --- | --- | --- |
| `CurrentPage() => ++_page` | Parameterless `Current<Noun>` directly returns an increment or decrement of the matching instance field. | Returning the field unchanged, incrementing a local or putting the write in a lambda. |
| `PreviewTitle(text)` | A value-returning `Preview<Noun>` writes the matching instance member from the input, changes a second state member and returns the first member. | Pure formatting, a temporary preview object, rendering commands or explicit `PreviewAndApply`. |

Use symbol identity for the write and return. Match identifier words at token boundaries. Reject
incidental logging, telemetry and cache writes as evidence for either member. Test the preview pattern
in evaluation mode before enabling it in project scans. A preview component can legitimately update
its own display state. If reviewers disagree, keep that pattern manual.

## EXP-NAM-001 — Contradictory results

**Goal.** Expand the [direct-return check][classifier] without mistaking an incidental call for the
result. Require a single unambiguous promise and matching contradictory evidence on every reachable
return. Keep the existing guard, mixed-return, nested-function and shadowed-symbol controls.

### C1. Add exact operation pairs (ten misses)

Test each pair independently. Bind the real method, containing type and overload in the
current compilation. Handle reduced extension methods via their original definitions. Match built-in
strings by type identity even when Roslyn displays `string`. Reject user lookalikes, custom comparers,
transformed arguments and compound promises. Start with a direct call on the original input.
Use whole words in the operation position. For instance, a name containing “Sum” as part of
“Summary” makes no arithmetic promise.

| Promise | Conflicting direct result | Protect |
| --- | --- | --- |
| Union | LINQ `Intersect` | `Intersection` returning the same call |
| Average or sum | LINQ `Sum` or `Average`, respectively | A sum divided by a count |
| Take a page | LINQ `Skip` alone | `Skip(offset).Take(size)` |
| File extension or directory | `Path.GetFileName` or `Path.GetExtension`, respectively | `Path.GetDirectoryName` with a fallback |
| Sine or cosine | Opposite `Math` or `MathF` function | A complementary angle or a user-defined function |
| Trim end or remove leading characters | `string.TrimStart` or `string.TrimEnd`, respectively | Removing the advertised edge |

### C2. Look through one materialization (two misses)

For `SkipRows` returning `rows.Take(n).ToArray()` and `SortAscending` returning
`stamps.OrderByDescending(x => x).ToArray()`, follow only the source argument of the bound
`Enumerable.ToArray` call. Require an unmodified source. For ordering, also require an identity key
and the default comparer. Keep both the outer result and the decisive inner operation as evidence.
Phrase the review as “SortAscending sorts in descending order before creating the array. Is that intended?”

Stop at `Reverse`, another ordering, a projection, a negated key, a custom extension or an unresolved
intermediate. An arbitrary descendant call, such as `Min` in a guard, cannot support this rule.

### C3. Test exact numeric shapes (four misses)

Handle one-parameter `Increment` returning `x - 1`, `Decrement` returning `x + 1`,
`IsPositive` returning `x < 0` and `IsOdd` returning `x % 2 == 0`. Verify parameter identity, operand
order, constant values, types and built-in operators locally. Keep sign tests to supported signed types
and parity to integers. Cover checked arithmetic and negative inputs. Describe the operation literally,
without promising behavior at overflow. Reject overloaded operators, variable steps, nullable lifting,
negated predicates and extra conditions. Export only a normalized operation kind and evidence ID.

**Defer six cases.** Two unit conversions require a trusted conversion specification.
`CommonIds` and `RoundUp` need more context. Two Get/Find cases concern missing-value contracts.
Keep that responsibility with [DB-08][standard] and its own scope review. Count overlapping locations
and duplicate advice separately. A concealed write at the same location remains a distinct question.

## EXP-NAM-003 — Vague names

**Goal.** Only ask about a vague name when the analyzer can describe a more specific operation.
This is the most subjective rule. Keep it manual outside the experiment.

1. **V0. Remove the known false alarm.** `CalculateWork(pressure, volume)` names a physical quantity.
   Treat a potential subject after `Calculate` or `Compute` conservatively when the only evidence is
   scalar arithmetic. Narrow the ambiguous use of “work” in this position. Keep `DoWork`, `Run` and
   `ComputeValue` controls. Do not special-case a class, fixture ID, variable name or formula.
2. **V1. Improve evidence for existing generic names (two misses).** For `Execute(route)` returning
   `route.Stops.Length`, recognize a bound array length on a named member. Protect `CountStops` and
   user-defined `Length` properties. For `RunTask` returning `price < floor ? floor : price`, require
   a built-in comparison of two stable operands and exact branch identities. Cite the lower-bound
   choice. Protect `ApplyMinimumPrice`, unrelated ternaries and a bare return. Test these separately.
3. **V2. Evaluate narrow name and behavior combinations (two misses).** Consider `ProcessInput`
   only with a direct string transformation and `ProcessList` only with a bound filtering operation
   on the returned sequence. Cite `Replace` or `Where` instead of a trailing `ToArray`. Keep
   `StripSpaces`, `FilterTitles`, named processors, interface implementations and callbacks clear.
   Reject a pattern if it also flags a legitimate generic input pipeline.
4. **Defer six ambiguous naming patterns.** `Solve`, `Prepare`, `UpdateData`, `TakeAction`,
   `HandleRoom` and `Go` can carry domain or framework meaning. Retain the original labels and
   count the misses. Do not turn these words into a global denylist.

## Integration and evaluation

### R0. Freeze the baseline before editing rules

- Use the implementation revision of PR #12 or its integrated equivalent. Record the SHA and
  [fixture manifest][corpus]. Reproduce the baseline counts before making changes. Set aside the
  independent families described in R2 before developing new patterns.
- Compare each candidate against the original Roslyn provider. Give each candidate its own
  revision. Compute any extra facts locally from the current bound model, outside the syntax cache.
  Keep them separate from the existing provider input. Preserve the Laya prompts, candidate filter,
  UniXcoder input and model-free default. Never send literal values, paths or source text to a model.
- In the experiment's `Roslyn` directory, keep extraction, matching and evidence selection separate.
  A candidate decision and its explanation must use the same validated facts. Extend
  `RoslynClassifier.Support`, `Explanations.Resolve` and response validation together. Reject
  unrelated spans even when their IDs exist. For a wrapper, check the decisive inner span separately.
  Matching any single keyword can accidentally validate the wrong operation. Keep bounds,
  cancellation, exclusions, freshness and incomplete-input behavior intact.
- Emit at most one primary question per method and target. Keep the existing priority of concealed
  writes, contradictions and then vague names. Never let a label change hide a regression.
  Leave the standard, catalog, CLI, IDE package, history and release gates unchanged.

### R1. Test each change against its closest counterexample

Add paired xUnit cases under `tests/EastGuard.Naming.Tests/Roslyn` before each change. Vary only the
name, only the operation or only the referenced symbol. Check the rule, exact evidence, factual text
and absence of competing reviews. Include source spans, a dependency-only edit and two target frameworks.
Verify that rebinding an unchanged call from a framework method to a user method removes the match.

Compare W1, W2, C1, C2, C3, V0, V1 and V2 separately, then combine the passing changes.
For C2, also compare against C1 alone. On the old 144 scored methods,
retain all 37 correct primary reviews, remove the one vague-name false alarm in V0 and introduce none.
Require zero new false reviews on development, calibration and the mostly-clear suite as well.
Log every added or lost decision locally. Publish only anonymous totals per change.

### R2. Decide on fresh evidence

1. Before tuning, reserve new English synthetic families with independently assigned labels. Include
   adversarial near matches, ordinary clear methods and adjacent cases from unrelated domains. Keep
   renamed variants together. Aim for at least 30 positives per rule and 300 clear methods overall,
   spread across families. Have a second reviewer label without seeing predictions or the first key.
   Report unresolved cases separately and freeze the key before evaluation.
2. On the same unseen cases compare the frozen baseline, each candidate and the combined runner.
   Count new true reviews, lost true reviews, new false reviews and removed false reviews by rule
   and family. Count missed positives even when skipped or uncertain. Report precision, recall,
   false reviews per 100 methods, evidence mismatches and 95% Wilson intervals. Report undefined
   rates explicitly. Keep the mostly-clear results separate. Compare case IDs and primary labels,
   so a wrong label on a real issue counts as a missed rule and a false review for the other rule.
3. Retain an expansion only if it recovers a genuine miss in a new family, loses no correct reviews,
   adds no false reviews and cites valid evidence throughout. For V0 require removal of the known
   error and preservation of valid cases. Disable failing patterns individually. After inspecting a
   failure, move that set to regression and use new families for the next independent decision.
4. For a wider pilot also require at least 90% precision, 70% recall, 20 actual and 20 predicted
   positives per rule. Repeat the [cost protocol][cost] with three cold starts and 20 warm one-edit
   runs on 100 methods. Keep added p95 under two seconds versus workspace-only and report memory.
   Run the explicit experiment tests and [repository checks][checks]. Record skipped checks.
   Passing these gates warrants further review only. Promotion requires a separate decision.

[results]: https://github.com/East-Garden/EastGuard/blob/b693fbcab4857a1b075616f63c6ee9bb5397bd65/docs/ExperimentalNaming.md#locked-english-results
[facts]: https://github.com/East-Garden/EastGuard/blob/b693fbcab4857a1b075616f63c6ee9bb5397bd65/experiments/EastGuard.Naming/Roslyn/MethodFacts.cs
[classifier]: https://github.com/East-Garden/EastGuard/blob/b693fbcab4857a1b075616f63c6ee9bb5397bd65/experiments/EastGuard.Naming/Roslyn/RoslynClassifier.cs
[corpus]: https://github.com/East-Garden/EastGuard/blob/b693fbcab4857a1b075616f63c6ee9bb5397bd65/experiments/fixtures/naming/README.md
[cost]: https://github.com/East-Garden/EastGuard/blob/b693fbcab4857a1b075616f63c6ee9bb5397bd65/docs/ExperimentalNaming.md#measured-cost
[standard]: ../docs/sources/en/Standard-01-12.md
[checks]: ../docs/Development.md#build-and-verify
