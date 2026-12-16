# Synthetic naming cases

For blind annotation, read **only** `Demo/*.cs`. Work in file and declaration order. Record a label
for every implemented method declaration, including overrides and interface implementations.
Ignore bodyless declarations, local functions, lambdas and accessors. Use the declaration's
containing type, signature and reachable body. Treat overloads separately.

- **Write** takes precedence for a query hiding a consequential state change. Exclude logging,
  cache fills, local computations and explicitly named commands. A call alone cannot prove a write.
- **Contradiction** applies to an incompatible result, including required Get versus optional Find
  lookup behavior under DB-08.
- **Vague** applies to an unconstrained generic name when a distinct operation is apparent in context.
  Protect framework and contract names.
- Use **Clear** when no review is warranted. Use **Uncertain** if the intent requires missing context.

## Answer key and reproducibility

`key.json` is scorer-only data. Keep it separate from classifier inputs and synthetic projects.
Each row maps `File` relative to Demo and zero-based UTF-16 `Start` at the method identifier
after LF normalization. `Evidence` lists alternatives. At least one case-sensitive fragment must
occur in a cited operation span for a matching primary review. An anchor match by itself cannot
validate a conclusion. `Secondary` preserves overlaps without counting extra primary predictions.
`Ambiguous` corresponds to `Uncertain`. Exclude those rows from accuracy denominators and report them.

The 420 implemented methods form 102 families. A family groups one synthetic type's variants.
The opaque ID is the first eight SHA-256 bytes of the UTF-8 string `20261216|File@Start`, in lowercase hex.
For family IDs, replace `File@Start` with the simple containing type name. Seed **20261216** is fixed.
All six smoke families in Samples belong to development. ServicesA–D contain 28 additional families per
review class. Within each original class stratum, sort family IDs in ordinal order and assign the first
ten to development, next six to calibration and last twelve to test. Four domain-ambiguity families in
Workflows use the same ordering with two, one and one families respectively. The other eight Workflows
families form the separate mostly-clear noise suite. The checked-in assignments are frozen before
scoring. Do not repartition after adjudication.

A second agent labeled all 420 methods from the six source files without access to the key or predictions.
415 labels agreed (98.8%). All five disagreements remain ambiguous. Fwhm, Takt, Norm and Magnitude
already lacked a settled domain convention. Fold was changed to uncertain before scoring because
normalization and case folding differ. The mostly-clear proportion uses only adjudicated cases.

The development, calibration, test and noise sets contain 150, 75, 147 and 48 methods. Paired methods
are correlated. Synthetic counts cannot estimate the prevalence of issues in application code.
Unreachable code, unused callbacks and local functions are deliberate negative controls. Validate
compilation, identifiers, body mappings, family isolation, coverage and provider schema from the root.

```powershell
dotnet test tests/EastGuard.Naming.Tests -c Release --filter FullyQualifiedName~Corpus
Get-FileHash experiments/fixtures/naming/Demo/*.cs,experiments/fixtures/naming/key.json
```

| Source file | SHA-256 over LF bytes |
|---|---|
| Samples.cs | B0EC2E184FA09823A9D2DA8A94867AD18C4271F530F3A1F432B2B543D45555EA |
| ServicesA.cs | B74692E0CE8C02FD4A95CEB3242F3511DB123AB55E94CCB435005FF8CA81BD7D |
| ServicesB.cs | 204DD1846690007BCA7B201ACB341DC25E877C0B920D75BE0A7D589044162781 |
| ServicesC.cs | 5E5A806B83CC5D488B77159FEAF51F0890C11C8C34CAC287AD66982CA8F23A0F |
| ServicesD.cs | 64A29328B5C5DFD8597E16FC8E0A91CAE3807866C0D4A7E42CC6DC847C3F9506 |
| Workflows.cs | 7F2B64BDBFD1FF1A1BB7AF809CFB47294EE2A4AB2C2A2EC0FF1980577CA45EF2 |
