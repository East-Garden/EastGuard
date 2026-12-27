# Code review checklist for C# and .NET

Version 1.0 · 15 December 2026 · [Coding standard](https://github.com/East-Garden/ReadableCodeStandard/blob/e116562fb12c8200048db0e34089590147654122/en/Standard.md) · [Agent guide](https://github.com/East-Garden/ReadableCodeStandard/blob/e116562fb12c8200048db0e34089590147654122/en/AgentGuide.md) · [Swedish original](https://github.com/East-Garden/ReadableCodeStandard/blob/e116562fb12c8200048db0e34089590147654122/sv/Kodgranskningschecklista.md)

Choose the sections relevant to the change. Trace a real use case from input to the saved or displayed result.
Start with risks of incorrect decisions, lost data and broken contracts. Look up the IDs in the standard.

## Quick review for every change

- [ ] I can explain what changed, who is affected and what must still work as before.
- [ ] The change follows explicit project rules, preserves others' work and excludes unrelated edits.
      (ARB-01, ARB-03, ARB-17)
- [ ] Readers can follow conditions, failures, side effects and persistence in execution order. (KF-03, MET-04)
- [ ] Name method results before passing them to calls or constructors, including awaited results. Verify the
      contract for technical values, conversions and observations directly inside assertions. Exclude business
      logic, side effects, further calls, awaits, conditions and assignments. Call the subject separately.
      Verify declarative patterns against the framework contract. (MET-04)
- [ ] Abstractions serve a concrete purpose. Callers that need the same business decision share one rule.
      (KF-04 to KF-06, DRY-01)
- [ ] Tests would catch the most likely regression. The report lists checks run and work remaining.
      (TEST-01, TEST-44, TEST-50)

## Responsibilities and readability

- [ ] Simple conditions stay inline. Complex ones have clear names. Meaningful subrules belong to the type that owns
      the data. (KF-01, KF-07)
- [ ] Time dependencies are explicit. Getters and setters have no hidden calls or side effects.
      (KF-09, KF-13, TEST-21)
- [ ] Methods with many arguments have been reviewed. Pagination has its own type. Ambiguous literals use named
      arguments. (MET-05, CS-09)
- [ ] Domain IDs and important values have suitable types. Tuples and anonymous types stay local and simple.
      (DOM-05, DOM-06, CS-02, CS-05)
- [ ] LINQ uses method syntax and readable steps. Lookups and complex loop conditions are easy to follow.
      (LINQ-02, LINQ-04, LINQ-05)
- [ ] Extracted code has a clear responsibility. No new local functions, regions, method bodies in interfaces or
      general helpers taking functions have slipped in. (CS-06, CS-08, DOK-07)

## Layers and persistence

- [ ] Project dependencies and visibility prevent direct repository access from presentation code. Application
      contracts require no EF knowledge. (ARK-02, ARK-03, DB-02)
- [ ] Domain models and database entities are separate. Tracked entities and `IQueryable` stay inside repositories.
      (DB-01, EF-04)
- [ ] Reads use appropriate projection and tracking. Lookups, sorting and pagination handle zero, one or many
      matches as specified. (DB-08, EF-02, EF-06)
- [ ] The unit of work is clear. Write methods save their changes. Atomic operations cannot leave partial updates.
      (DB-05)
- [ ] Base updates preserve independently edited relationships. Full collection replacement handles removals and
      empty selections. (DOM-02, EF-08)
- [ ] Revised queries avoid unnecessary calls and preserve handling of duplicates and missing values. (ARB-10)
- [ ] The user knows about schema changes. Relevant migrations and data upgrades have been verified. Shared changes
      require approval. (ARB-13, TEST-24, TEST-51)

**Relationship scenario.** Load a case, save a note in another unit of work, then update the status using the
older model. Verify the status and note in a fresh context. (TEST-29)

## Errors, APIs and asynchronous code

- [ ] Required and optional lookups have distinct behavior. Empty collections are iterable. Technical failures
      cannot appear as missing results. (DB-08, NULL-03)
- [ ] The server checks current state. Exception types determine handling. Presentation code supplies user-facing
      text. (FEL-01, FEL-02, FEL-05)
- [ ] Cancellation propagates to a deliberate boundary. Behavior after a successful save is clear.
      (ASYNC-02, ASYNC-05)
- [ ] API contracts separate writable inputs from responses. External consumers and compatibility were assessed
      before any contract change. (API-03, ARB-12)
- [ ] The client works independently of application code. The caller maps requests and responses. The client
      translates known and unknown errors as specified. (API-06, API-10, API-11)

**Error scenario.** Return HTTP 409 twice, once with a known problem type and once with an unknown one.
Verify the exception types and relevant details even when the error text changes. (TEST-35)

## Blazor and user flows

- [ ] Each state has one owner and a suitable lifetime. Two instances of the same component operate independently.
      (BLZ-07, BLZ-08)
- [ ] Stale responses cannot overwrite current data, show errors in the wrong view or clear a newer loading
      indicator. (BLZ-11)
- [ ] Editing uses a dedicated model. Errors appear by the right fields. Cancellation and navigation protect unsaved
      changes. (FORM-01, FORM-05, FORM-09)
- [ ] Repeated clicks cannot trigger unintended duplicate operations. Retrying a read after a confirmed save repeats
      only the read. (FORM-10, FORM-11)
- [ ] Where possible, affected views have been opened and checked for relevant screen sizes, labels, keyboard
      control, focus, error feedback and console issues. (UI-05, TEST-43)

**Loading scenario.** Switch quickly from 123 to 456 and back to 123. Let the first request finish last.
Verify that the latest request wins even when the first and last IDs match. (BLZ-11)

## Tests, style and delivery

- [ ] Tests verify a coherent outcome and the absence of unwanted side effects. Internal restructuring that
      preserves behavior should rarely require test changes. (TEST-04, TEST-15, TEST-22)
- [ ] Fixed scenarios are reproducible. Database tests isolate data without rollback. Interference between runs has
      been assessed. (TEST-19, TEST-25)
- [ ] For a bug fix, a test failed for the right reason before the fix where practical. Inconsistent results have
      been investigated or disclosed. (TEST-44, TEST-48)
- [ ] Naming, file structure, spacing and wrapping follow conventions. Comments explain decisions. Relevant contract
      exceptions are documented. (NAM-01, DOK-01, DOK-05, FMT-08, STR-01)
- [ ] New packages are justified and upgrades limited to the task. Git operations and environment changes stay
      within the user's authorization. (ARB-08, ARB-09, ARB-16, TEST-51)

## Write a finding

Give the file and line, triggering scenario, observable consequence, recommended action and verification step.
Distinguish confirmed defects, risks and style suggestions. Group deferred decisions under ARB-07.

**Example** · `CaseDetailsPage.razor.cs`, `SaveAsync`. If a reload fails after a confirmed write, the page
offers another save. This can record the action twice. Confirm the save and offer a retry of the read.
Simulate a read failure and verify that only one write occurs. (FORM-11)
