# Fresh naming review cases

This is the independently labeled suite for the
[Roslyn naming precision plan](https://github.com/East-Garden/EastGuard/pull/15).
It contains 608 English synthetic methods in 184 families, separate from the
[original development and regression fixtures](../naming/README.md).
Keep this set out of threshold selection and rule design. After inspecting results,
use these examples for regression and reserve new families for the next decision.

For blind review read only `Demo/*.cs`. Label implemented methods in declaration order within
each file. Include implemented callbacks. Skip declarations without bodies. Consider the type,
the signature and reachable behavior. Use the same priority order as the first suite.

- **Write** identifies a consequential state change hidden by a query.
- **Contradiction** identifies an incompatible result.
- **Vague** identifies a generic name hiding a more specific operation.
- **Clear** protects an adequate name or an operation without grounds for a review.
- **Uncertain** records unresolved intent separately.

## Scope and limitations

Classes represent families, with related names, operations and counterexamples kept together.
The suite includes ordinary reads and commands, copied values and direct mutations, display
components, user-defined contracts, arithmetic, sequence operations and input-processing stages.
Some families intentionally share an operation shape across distinct types. Do not treat
repeated shapes or paired variants as independent samples of real-world C# projects.
Use case-level and family-level counts together. The original mostly-clear workload remains
separate. No repository code, customer data or model responses were used as source examples.

The initial source review raised two wording or behavior issues before scoring. Four local
increments in Resources and five bounded predicates in Measurements were clarified. Keep those
nine methods and all their family members separate. These 31 cases form the `controls` split.
The independent reviewer agreed with the author on 564 of 577 remaining methods in 175 families.
The 13 disagreements stay in `fresh` as uncertain, outside denominators. That leaves 411 clear cases,
55 contradictions, 48 concealed writes and 50 vague names. No predictions informed the labels.

## Identity and reproducibility

The key follows the same `Answer[]` format as the original suite. Source locations are identifier
offsets in UTF-16 after LF normalization. IDs use the first eight SHA-256 bytes of the UTF-8 string
`20261217|File@Start`, in lowercase hex. Substitute the containing class name for `File@Start` to
derive each family ID. All rows have `Smoke` equal to false.

Evidence strings are alternative case-sensitive anchors for the decisive source operation.
A matching substring alone cannot establish that the cited operation is the right one. For example,
after array materialization verify the inner selection or ordering as well as the wrapper.
The answer key belongs to the scorer. Never include it in the source project or provider input.

| File | Methods | SHA-256 of UTF-8 source with LF endings |
|---|---:|---|
| Editing.cs | 124 | 08B8174696B8E3B05AE5E5CE1051703403C9B61C88F6D479045C08482FDDDEB1 |
| Measurements.cs | 107 | 92EB7CDC641795A5C8522CA50E4220C7DE09EDAB46B3E892A5970D129F88FEB8 |
| Processing.cs | 172 | CE530FE533C318784578F2438680250732DBCAF026B614E1421B79FCDD4C7869 |
| Queries.cs | 100 | ADFA21ADFC805F23ED34014A3D25C3EB33F106D4D52246183D2AD540DBE6657D |
| Resources.cs | 105 | D7067CD334CA0F6E55B2510F65CA042EC437EB2E96BCCAB36A8FD52F27BC42FB |

The initial author key SHA-256 before independent adjudication was
`05B91607DC5E25B0340DD5396F56FC8E998EB5530EB16317EA3CBC9F949781A3`.
The final key SHA-256 is `26f5f83eff8449dc285a4960e6e8070613806e46c1ee6301e5fdc4933e9f4886`.
The manifest SHA-256 is `0f024e51054fef64581fa4465f307bc44dde307bd8fe6728b0317e8caa11f9a0`.
