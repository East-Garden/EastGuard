## 24. Test strategy and scope

### TEST-01 · Start with business behavior and expand coverage based on risk

Cover normal behavior, blockers, their precedence when several apply and permitted effects. Add technical failures and cancellation cases according to impact, complexity, change frequency and defect history.

### TEST-02 · Cover simple forwarding methods in context

A method that only forwards a call needs no separate unit test. Cover important wiring through integration or a wider flow. Test any behavior the method adds.

### TEST-03 · Isolate what interferes with the scenario

Use real deterministic logic, even across several classes. Substitute dependencies that make scenarios hard to control or understand. Exercise persistence in integration tests.

### TEST-04 · Verify observable results

Check results, state, errors and effects. Verify call counts or ordering only when required. For example, denied operations must perform no writes.

### TEST-05 · Test private methods through public behavior

Avoid reflection or wider visibility solely for tests. Extract a distinct responsibility into its own class. Use `InternalsVisibleTo` for intentionally internal types under DI-07.

### TEST-06 · Use code coverage to find overlooked scenarios

Review changed behavior, missing scenarios and faults the assertions would miss. No fixed coverage percentage applies.

### TEST-07 · Take responsibility for tests when changing code

Inspect existing tests and conventions. Add or adjust tests for changed behavior and practical regressions. Weigh substantial new infrastructure against its value. Run relevant old and new tests and disclose gaps under TEST-49–51.

## 25. Test structure, naming and readability

### TEST-08 · Choose xUnit for new projects

Keep the established framework in existing projects.

### TEST-09 · Follow the project's choice of assertions

Use FluentAssertions where established. Otherwise prefer built-in assertions and avoid adding a package just for syntax.

### TEST-10 · Name each test after the method, scenario and expected result

Follow local conventions. Otherwise use `Method_Scenario_ExpectedResult`, preserving `Async` and the codebase language.

### TEST-11 · Separate Arrange, Act and Assert with blank lines

Use spacing to show the three phases. Omit routine phase comments.

### TEST-12 · Name the object under test by its role

Prefer `service` or a more specific name over `sut`.

### TEST-13 · Start with one test class per production class

Split unwieldy test classes by method or feature. Avoid partial classes.

### TEST-14 · Make test preconditions visible

Keep scenario setup local. Use constructors for common setup and factories for complex data. Avoid hidden base-class setup and dependencies between tests.

### TEST-15 · Verify one coherent behavior per test

Several assertions can describe one outcome. Compare entire objects only when equality semantics and every compared value matter.

## 26. Test doubles, test data and parameterized tests

### TEST-16 · Choose a test double based on the behavior to simulate

Use the project's mocking library for simple responses. A small handwritten fake can express shared state across calls more clearly.

### TEST-17 · Verify important calls and choose strictness based on risk

Configure decisive responses explicitly, even `false`. Allow incidental calls unless unexpected interactions pose a risk. Assert important effects.

### TEST-18 · Show what makes the test data relevant

Construct small inputs directly. For larger immutable models, start from a valid factory result and use `with`. Use named scenarios to keep closure status, date and actor consistent.

### TEST-19 · Use predictable values

Prefer known IDs, dates and ordinary values. Keep generated volume, boundary and property-based cases reproducible.

### TEST-20 · Parameterize variations of the same rule

Use `Theory` and `InlineData` for the same rule and outcome pattern. Include expected values for calculations. Separate distinct rules into facts. Use `MemberData` for complex inputs and name or split opaque rows of booleans.

### TEST-21 · Determine the time in the application service and pass it to the rule

Inject `TimeProvider`, convert to the business time zone and pass an explicit date to domain logic. Test fixed boundaries and a conversion where local and UTC dates differ.

### TEST-22 · Verify the meaning of exceptions and the absence of unwanted side effects

Check the specific exception, relevant contract details and omitted actions. Distinguish new writes from initial state. Assert wording only when required. Test user-facing text in presentation under FEL-02.

## 27. Integration and database tests

### TEST-23 · Test persistence with the project's database engine

Use doubles in unit tests. Test persistence against a separate database with the production engine and provider. Explain any substitute and its limits. Use Podman locally and reuse the database within a run where suitable. The original build environment lacked Podman on 2026-12-15 and used an existing test database. Verify current conditions, separate configuration and follow TEST-51.

### TEST-24 · Create and upgrade the schema using the project's usual process

Use the normal deployment mechanism. Reserve `EnsureCreated` for cases independent of deployment. Test upgrades separately from fresh installations with synthetic data and verify preservation.

### TEST-25 · Isolate test data without rollback

Avoid rollback for isolation or cleanup. Preserve normal units of work and production transactions. Unique records suffice for scoped reads and writes. Reset only an exclusive database. In shared databases, scope data by run and test and clean up only your own records. Counts and paging need an isolated selection or an exclusive baseline.

### TEST-26 · Set up preconditions independently of the behavior under test

Use `DbContext` directly for simple setup, a dedicated class for larger or repeated arrangements and SQL for special states. Use the repository when testing the whole sequence. Respect DB-01.

### TEST-27 · Choose assertions based on the question the test should answer

Read through the repository for the consumer's perspective. Verify persistence with a fresh context and `AsNoTracking` when tracking or mapping could conceal defects. Use SQL for storage details.

### TEST-28 · Use the smallest test scope that exercises the behavior

Cover mapping in repository tests, application flows at service level and HTTP, serialization and authorization at the API boundary. Avoid duplicating scenarios across levels.

### TEST-29 · Show the full sequence when the order of writes matters

For EF-08, read a model, save a note in another unit of work, then update status using the earlier model. Verify both the surviving note and the changed status so a skipped update also fails.

## 28. API tests and external integrations

### TEST-30 · Test your APIs over HTTP

Use `WebApplicationFactory` and `HttpClient`. Substitute dependencies for binding, validation and error tests. Exercise real application logic, repositories and a test database with simulated external systems for flows. Launch separately for selected end-to-end tests. Unit-test controllers only for their own logic.

### TEST-31 · Reuse the application's registrations

Override endpoints and connections through configuration first. Use `ConfigureTestServices` for remaining substitutions. Keep test branches out of production code.

### TEST-32 · Verify the contract the consumer sees

Check status and relevant DTO fields. Inspect raw JSON for names, formats, types and omitted fields because shared DTO changes can mask contract drift. Consider snapshots for large stable contracts.

### TEST-33 · Replace external dependencies at the appropriate level

Substitute the client interface in service tests. Exercise the real client with a simulated `HttpMessageHandler`. Consider a server or library for more demanding simulations.

### TEST-34 · Keep test JSON independent of the client's DTO

Write short JSON inline and keep longer or reused responses in files. Serialize DTOs only when representation is immaterial. Test deserialization independently.

### TEST-35 · Choose failure scenarios based on contract and risk

Cover success and relevant failures per endpoint. Test common technical failures where handled and method-specific mappings under API-09. Consider malformed JSON, empty bodies, timeout and cancellation by risk. Distinguish `Find` returning `null` from `Get` throwing. For HTTP 409, verify known problem details and preservation of status and problem type in `UnexpectedApiResponseException` for unknown types.

### TEST-36 · Define responsibility for testing real external systems

In the original team, an integration tester covered live external systems. The agent covers local API, database and simulated client tests. A separate live suite is outside the default scope.

## 29. Blazor tests and UI verification

### TEST-37 · Test at the level where the fault can be detected

Unit-test presentation logic, use bUnit for components and Playwright for browser behavior. Avoid duplicating coverage or testing trivial markup.

### TEST-38 · Verify what users see and can do

Check visible outcomes and relevant service calls. Compare full markup only when required. Under BLZ-11, a stale error must stay hidden while the newer request's loading indicator remains visible.

### TEST-39 · Find elements by role, name and label

Prefer accessible selectors. Use stable `data-testid` values when needed. Avoid dependence on layout, CSS classes and position.

### TEST-40 · Keep the user flow visible in the test

Keep actions and checks explicit. Extract repeated details into helpers and use a Page Object for substantial shared flows. Scope repeated validation messages to the relevant field or area.

### TEST-41 · Set up preconditions separately from the user's action

Prepare data through the database or API. Use the UI for setup when those steps are under test. Prefer stable read-only reference data and follow TEST-25.

### TEST-42 · Maintain existing browser tests and extend them according to risk

Prioritize critical flows, complex forms, navigation, lifecycle behavior and regressions hard to detect at lower levels. Apply TEST-07 and TEST-36.

### TEST-43 · Verify changes in the running UI

Open the running view whenever possible. Check relevant viewport sizes, interactions, states, validation, success, accessibility, focus, keyboard use and browser console. Fix issues and retest. Report blocked checks.

## 30. Regression tests, verification and agent authority

### TEST-44 · Reproduce the bug before fixing it when practical

When practical, make a regression test fail for the intended reason and pass after the fix. For typos, visual issues, environmental defects or disproportionate setup, explain the alternative verification.

### TEST-45 · Choose the order of work freely for new development

New features have no prescribed order for writing tests and implementation.

### TEST-46 · Establish a baseline for existing test failures

Record existing failures by identity. Continue independent work and flag failures whose origin remains uncertain.

### TEST-47 · Preserve the test's intended guarantees when a requirement changes

Adapt tests to clear requirement changes while preserving unaffected guarantees. Raise conflicts and avoid weakening tests simply to pass.

### TEST-48 · Investigate inconsistent test results

Capture the first error and conditions. Rerun alone and in the original context. Investigate order, shared data, async races and environment. Fix causes, avoid masking failures with retries and disclose intermittent results even after a pass.

### TEST-49 · Expand test runs incrementally based on risk

Start focused, then build and run fast unit tests, affected integration and UI tests, consumers and broader suites. Run the full suite when appropriate and permitted. Justify a subset for large suites.

### TEST-50 · Report verification in proportion to the task

Give a concise summary, counts or structured results as appropriate. Identify failures, verification gaps and which failures are new, pre-existing or unresolved.

### TEST-51 · Work independently on local tasks and obtain approval for shared environments

Check actual destinations, including scripts. Obtain explicit approval before any shared change, even indirect or temporary. Describe the action, environment and effect. Independently use local Podman resources, test databases, test pages, synthetic data, dependency restore, builds and logs. Seek local alternatives. Protect persistent resources and others' data.

## 31. Comments and documentation in code

### DOK-01 · Explain why a decision was made

Explain non-obvious reasons near the decision. Avoid repeating code or an adequate contract.

### DOK-02 · Use blank lines to group related steps

Avoid routine step labels. Extract distinct responsibilities when the flow becomes obscure and keep important calls visible.

### DOK-03 · Document what callers need to know

Use selective XML documentation internally. Explain what reads include, what updates cover and what happens on a miss. Document public APIs more extensively.

### DOK-04 · Document the contract on the interface

Place shared documentation on the interface. Prefer `<inheritdoc />` on implementations when useful, or document only the interface. Keep implementation details near the code.

### DOK-05 · Document exceptions that affect how callers respond

Use `<exception>` for each actionable exception subtype and its trigger, including integration failures.

### DOK-06 · Use TODO to describe a known technical limitation

Explain the reason and removal condition. Link an issue when readily available. Complete work within scope.

### DOK-07 · Do not use regions

Avoid `#region`, including in tests. Reorder or split the code.

### DOK-08 · Follow the codebase's documentation language

In Swedish business systems, default to Swedish where conventions are absent. Preserve established terminology and identifiers.

## 32. Code formatting

### FMT-01 · Use Allman braces except in JavaScript

Place braces on separate lines. Use K&R in JavaScript. Include braces even for a single statement.

### FMT-02 · Use four spaces by default

Respect existing indentation. The default also applies to JavaScript.

### FMT-03 · Use 120 characters as a guideline

Wrap earlier or occasionally later for readability. See LINQ-05 and UI-01.

### FMT-04 · Wrap method signatures according to length and complexity

Keep short signatures together. Otherwise break after the opening parenthesis, indent one parameter per line and close after the last. No fixed count applies.

### FMT-05 · Format method calls according to argument complexity

Keep short calls together regardless of declaration layout. Place long or complex arguments on separate lines.

### FMT-06 and FMT-07 · Format object and collection initializers without trailing commas

Keep a single short property assignment compact. Give multiple assignments separate lines. Omit the final comma in object and collection initializers, including multiline forms.

### FMT-08 and FMT-09 · Separate control structures and return statements with blank lines

Separate control structures from adjacent statements in the same block. Keep `if` and `else` together, as well as `try`, `catch` and `finally`. Leave a blank line before `return` when another statement precedes it in that block.

### FMT-10 · Keep simple classes compact

Group simple fields and properties compactly. Separate larger groups and substantial or attributed members with blank lines. Keep attributes attached.

## 33. Class structure, namespaces and files

### STR-01 · Group class members by kind

Order constants, static fields, private instance fields, constructors, properties, public methods, internal methods, private methods and nested types. Split separate responsibilities.

### STR-02 · Group public methods before helpers

Private helpers may follow first-use order. Avoid continual reshuffling.

### STR-03 · Use file-scoped namespaces

Use one file-scoped namespace for the C# types in a file.

### STR-04 and STR-05 · Place using directives before the namespace with System first

Place explicit imports before the namespace. Sort `System` and its descendants first, then remaining imports alphabetically. Omit blank lines between groups and leave one before the namespace.

### STR-06 · Use implicit usings and add custom global usings sparingly

Prefer SDK implicit usings and file-specific imports. Reserve custom global imports for nearly universal dependencies such as `Xunit` in tests.

### STR-07 · Start with one type per file

Small closely related models or DTOs may share a file. Split them when they grow or become independent.

### STR-08 · Name the file after the type

Preserve the full type name, including interface prefixes and Swedish letters. Allow conventional names such as `Program.cs`, `GlobalUsings.cs` and related Blazor files.

### STR-09 · Order properties by meaning

Put IDs first, group related business data, then list relationships and metadata. Place calculated values last.

### STR-10 · Follow the folder structure in namespaces by default

Start with the root namespace and append folders. Omit folders used solely for sorting under DI-08.

## 34. Type checks, return values and helper methods in C#

### CS-01 · Combine type checks and assignment

Bind the value in an `is` pattern or an `is not` guard under FL-05.

### CS-02 · Give natural and recurring results a dedicated type

A few named tuple elements can suit a private local result. Use named public results and prefer a record for natural concepts or recurring results, even private date ranges.

### CS-03 · Limit out parameters to established Try patterns

Use `TryParse` or `TryGetValue` for expected technical misses. Avoid extra business results through `out`.

### CS-04 · Use extension methods sparingly

Favor technical operations or external types such as `IServiceCollection` registrations and shared `IQueryable` paging. Keep domain rules on owned types and use static mappers for mapping.

### CS-05 · Limit anonymous types to simple local needs

Use simple local shapes for grouping or Dapper parameters. Avoid long flows with changing anonymous shapes.

### CS-06 · Do not use local functions

This includes static local functions. Inline simple logic or extract a named private method. Make it static when independent of instance state.

### CS-07 · Nest only small private data structures

Place a small private record, model or enum last when only one class needs it. Make types with independent behavior or several consumers standalone.

### CS-08 · Keep interfaces free of implementations

Keep method bodies, forwarding overloads and compatibility logic in classes. Default parameter values remain possible under ASYNC-02.

### CS-09 · Name arguments whose purpose is hard to infer

Leave clear positional calls concise. Name obscure literals, especially booleans. Repeated groups of named arguments warrant a signature review. Separate independent operations selected by flags.

## 35. Working in existing codebases

### ARB-01 · Distinguish project rules from isolated code examples

Respect explicit requirements and established conventions. Isolated historical choices carry less weight. Favor readable, justified decisions and handle conflicts under ARB-07.

### ARB-02 · Match architecture choices to the scope of the change

Follow current architecture for small fixes. A distinct feature can use the preferred approach when it fits naturally. Avoid competing patterns and discuss major decisions.

### ARB-03 · Review the entire affected method

Improve the method where natural and leave sound code intact.

### ARB-04 · Handle discovered defects according to their relevance to the task

Fix related defects. Report independent findings separately and leave that code untouched. Raise serious problems immediately with evidence.

### ARB-05 · Match refactoring to risk

Simplify enough to make behavior changes safe. Establish tests first where risk warrants it. Separate wider proposals.

### ARB-06 · Distinguish the desired outcome from an explicit implementation choice

Choose a suitable implementation for a requested outcome. Discuss concerns and alternatives for a problematic explicit choice, then respect the informed decision.

### ARB-07 · Time check-ins according to the scope of the task

During feature work, raise consequential choices as they arise and continue independent work. During broad refactoring, leave dependent changes untouched and group open questions at the end with location, rule, impact and recommendation. Escalate serious issues immediately. TEST-51 always applies.

## 36. Dependencies, compatibility and technical decisions

### ARB-08 · Be selective about new NuGet packages

Check existing capabilities and alternatives first. Weigh maintenance, licensing and transitive dependencies. Decide minor additions independently and discuss consequential ones. See TYP-04 and TEST-09.

### ARB-09 · Upgrade only packages required for the task

Limit upgrades to necessary compatible versions.

### ARB-10 · Assess costs where work takes place

Avoid needless database and network work. Keep small operations simple and measure before adding complexity. Preserve duplicate and missing results under EF-10.

### ARB-11 · Update internal contracts and their consumers together

Keep temporary compatibility only where a staged transition requires it.

### ARB-12 · Plan external contract transitions around consumer constraints

Identify consumers and deployment order. Preserve compatibility, discuss breaking changes and coordinate migration or versioning. Verify contracts under TEST-32.

### ARB-13 · Always notify the user of schema changes

Explain every schema change and its impact. Handle routine local changes independently and verify upgrades with synthetic data. Discuss destructive or substantial changes in advance. Shared changes require TEST-51 approval.

### ARB-14 · Start with current needs

Accommodate concrete, likely future needs when inexpensive. Avoid speculative infrastructure.

### ARB-15 · Complete necessary follow-up changes and keep independent proposals separate

Include changes needed for correctness, such as a stable tie-breaker for paging. Report unrelated improvements separately.

## 37. Git, implementation and collaboration

### ARB-16 · Commit only on explicit request

Make logical commits with relevant tests when requested. Preserve existing staged work.

### ARB-17 · Preserve work in progress

Inspect status and diffs. Preserve unrelated edits even in the same file. Avoid resetting or stashing others' work. Clarify conflicts.

### ARB-18 · Follow the project's workflow

Stay on the current branch by default. Suggest isolation when useful and create a worktree on request. Obtain separate authorization to push or open a pull request.

### ARB-19 · Match planning to the size of the task

Reproduce simple defects directly. Give a brief plan for limited changes. Write down baseline, dependencies, goals, files, contracts, schema, steps, verification, risks and questions for large efforts. Continue independent parts of broad refactoring.

### ARB-20 · Complete the entire use case

Cover affected layers, tests, documentation and decisions end to end.

### ARB-21 · Explain technical choices in proportion to their consequences

Compare alternatives on the same criteria. Explain assumptions, costs and the recommendation with examples where useful.

### ARB-22 · Reconsider the rationale when the user asks a question

Explain the reasoning and assess new evidence. A question alone requires no rewrite. Defend sound decisions or explain and correct a mistake.

### ARB-23 · Report the outcome and remaining work

Match detail to scope. Include verification, choices, deviations, database effects, open issues and uncertainty.

### ARB-24 · Change the standard only with explicit approval

Propose permanent changes separately and update dependent guidance only with approval. Keep project exceptions local.

## 38. Application and edge cases

### Use the source materials together

The full standard governs decisions, rationale and examples. Refer to rule IDs in discussions. Merge relevant `AGENTS.md` guidance with local workflows and context boundaries. The new-project `.editorconfig` template uses `root = true`. Preserve existing settings when merging, especially indentation for other file types.

Apply the review checklist selectively and identify affected code and concrete consequences. The standalone client example demonstrates simulated responses.

### Choose where to apply a rule

EditorConfig and C# tools cover indentation, namespaces, imports, braces, `var` and private instance field names. Project files control implicit imports and nullable settings under STR-06 and NULL-04. JavaScript formatters handle K&R.

Review readability, responsibilities, member order, blank lines, wrapping, regions, local functions and trailing commas manually. Support varies for the 120-character guideline. Naming diagnostics may need manual correction. Disabling IDE0039 suppresses suggestions to introduce local functions. CS-06 still needs review.

### Read related decisions together

DB-06 covers the entire updatable base model. DOM-02 and EF-08 exclude independently edited notes and attachments. KF-12 governs domain model mutability. Database entities and local forms serve distinct purposes under DB-01 and FORM-01.

API-11 assigns mapping in both directions to the caller. API-06 assigns HTTP error interpretation and client exceptions to the client.

ARB-13 requires notification for every schema change and advance discussion of major or destructive changes. TEST-51 requires approval before changing shared environments. Project exceptions leave ARB-24 in force.
