# EastGarden Readable Code Standard

**Version 1.0** · Formal specification · C# and .NET

**Status** · East Garden project standard, including the 18 December 2026 amendment to MET-04

## Abstract

This document specifies how to express business decisions, isolate state changes and verify observable
behavior in C# and .NET systems. It covers implementation, review and collaboration. Each requirement
uses the same identifier as the [practical guide](https://github.com/East-Garden/ReadableCodeStandard/blob/e116562fb12c8200048db0e34089590147654122/en/Standard.md).

## Scope and conformance

A conformance assessment identifies the version, project and change under review. Authors and reviewers
MUST apply clauses relevant to that scope. Framework-specific clauses apply only where that framework
is used. Explicit project requirements take precedence under ARB-01. Reviewers SHOULD report local
exceptions with the affected ID, rationale and impact. A local exception does not amend the standard.

The key words **MUST**, **MUST NOT**, **SHOULD**, **SHOULD NOT** and **MAY** are interpreted
as described in BCP 14 ([RFC 2119](https://www.rfc-editor.org/rfc/rfc2119) and
[RFC 8174](https://www.rfc-editor.org/rfc/rfc8174)) only when they appear in all capitals.

| Term | Effect on conformance |
|---|---|
| MUST / MUST NOT | A requirement or prohibition. An unapproved departure fails the applicable clause. |
| SHOULD / SHOULD NOT | A recommendation. Departure requires a valid reason and an understanding of the consequences. |
| MAY | A permitted option. |

Sections 1–37 contain the requirements. Section 38 and the examples in the guide are informative.
The [Swedish source](https://github.com/East-Garden/ReadableCodeStandard/blob/e116562fb12c8200048db0e34089590147654122/sv/Standard.md) resolves ambiguity. Tool coverage and scores do not establish conformance.

## Contents

- [1. Code flow and conditions](#1-code-flow-and-conditions)
- [2. Computed properties on domain models](#2-computed-properties-on-domain-models)
- [3. Mutability and assignments](#3-mutability-and-assignments)
- [4. The database boundary](#4-the-database-boundary)
- [5. Methods and responsibilities](#5-methods-and-responsibilities)
- [6. Naming](#6-naming)
- [7. Variables, types and intermediate results](#7-variables-types-and-intermediate-results)
- [8. Conditions and control flow](#8-conditions-and-control-flow)
- [9. LINQ, iteration and collections](#9-linq-iteration-and-collections)
- [10. Domain models and business rules](#10-domain-models-and-business-rules)
- [11. Records, value objects and API contracts](#11-records-value-objects-and-api-contracts)
- [12. Interfaces, dependencies and registration](#12-interfaces-dependencies-and-registration)
- [13. Duplication, reuse and generic code](#13-duplication-reuse-and-generic-code)
- [14. Error handling and validation](#14-error-handling-and-validation)
- [15. Null handling and compiler warnings](#15-null-handling-and-compiler-warnings)
- [16. Asynchronous work, parallelism and cancellation](#16-asynchronous-work-parallelism-and-cancellation)
- [17. Entity Framework Core and database access](#17-entity-framework-core-and-database-access)
- [18. Architecture, layers and project structure](#18-architecture-layers-and-project-structure)
- [19. Design patterns](#19-design-patterns)
- [20. API design and contracts](#20-api-design-and-contracts)
- [21. Blazor and Razor components](#21-blazor-and-razor-components)
- [22. Blazor forms, validation and saving](#22-blazor-forms-validation-and-saving)
- [23. Razor markup, CSS and reusable components](#23-razor-markup-css-and-reusable-components)
- [24. Test strategy and scope](#24-test-strategy-and-scope)
- [25. Test structure, naming and readability](#25-test-structure-naming-and-readability)
- [26. Test doubles, test data and parameterized tests](#26-test-doubles-test-data-and-parameterized-tests)
- [27. Integration and database tests](#27-integration-and-database-tests)
- [28. API tests and external integrations](#28-api-tests-and-external-integrations)
- [29. Blazor tests and UI verification](#29-blazor-tests-and-ui-verification)
- [30. Regression tests, verification and agent authority](#30-regression-tests-verification-and-agent-authority)
- [31. Comments and documentation in code](#31-comments-and-documentation-in-code)
- [32. Code formatting](#32-code-formatting)
- [33. Class structure, namespaces and files](#33-class-structure-namespaces-and-files)
- [34. Type checks, return values and helper methods in C#](#34-type-checks-return-values-and-helper-methods-in-c)
- [35. Working in existing codebases](#35-working-in-existing-codebases)
- [36. Dependencies, compatibility and technical decisions](#36-dependencies-compatibility-and-technical-decisions)
- [37. Git, implementation and collaboration](#37-git-implementation-and-collaboration)
- [38. Application and edge cases](#38-application-and-edge-cases)

## 1. Code flow and conditions

### KF-01

Simple conditions SHOULD appear at the point of use.

### KF-02

Authors SHOULD name only the parts of a condition that need explanation.

### KF-03

Authors SHOULD keep a decision in its flow. They MAY extract a central domain concept, shared operation or distracting detail. Length alone SHOULD NOT determine extraction.

### KF-11

Authors SHOULD avoid helpers that accept functions and SHOULD prefer LINQ method syntax with named steps where needed.

### KF-04

Independent decisions MAY repeat a simple expression when their rules can change independently.

### KF-05

Callers that make the same business decision MUST share one definition, regardless of its size.

### KF-06

A domain object SHOULD own a shared rule when it holds all the required information.

## 2. Computed properties on domain models

### KF-07

An inexpensive, pure decision based only on current object state SHOULD be a computed read-only property. Getters MUST NOT perform expensive work or external calls.

### KF-08

Short expression bodies SHOULD fit on one line. Longer ones SHOULD break after `=>` with one condition per line.

### KF-09

Calculations requiring parameters or local variables SHOULD use a method. Time-dependent decisions MUST receive time explicitly.

### KF-10

A subcondition SHOULD have its own property only when it has independent business meaning.

## 3. Mutability and assignments

### KF-12

Domain state SHOULD be immutable. Ordinary updates SHOULD use `with` and pass the revised model to the repository. Persistence entities MAY have public setters.

### KF-13

Setters MUST change only the intended value and MUST NOT trigger other operations. Repositories SHOULD assign entity fields directly and MUST NOT expose mutable entities to application code.

## 4. The database boundary

### DB-01

Domain models and persistence entities MUST be distinct types even if their fields match. Entities MUST contain neither business logic nor computed properties. Repositories MUST map between the types.

### DB-02

Repositories MUST encapsulate Entity Framework (EF), tracking, mapping and persistence. Application contracts MUST be independent of the storage technology.

### DB-03

Each unit of work MUST have a clear owner, write scope and commit point.

### DB-04

Repositories SHOULD offer operations specific to the model. They MAY add specialized operations for concrete use cases.

### DB-05

Each write SHOULD complete one unit of work. Success MUST mean the changes were saved. Atomic changes SHOULD use one dedicated operation. General coordination SHOULD require a recurring need.

### DB-06

By default a write MUST persist every updatable field of the supplied base model. The contract MUST identify narrower scopes and MUST NOT silently discard accepted changes. Independently edited children are excluded.

### DB-07

Concurrent writes SHOULD use last-write-wins unless a concrete requirement justifies version checks or locks. Authors SHOULD discuss overwrite risk before choosing a concurrency policy.

### DB-08

`Get` MUST throw on absence. `Find` MUST return a nullable result and callers MUST handle absence explicitly. Both operations MUST distinguish a technical failure from absence.

### DB-09

Repository names SHOULD identify the operation, object and lookup key, including ID. Overloads alone SHOULD NOT distinguish keys.

## 5. Methods and responsibilities

### MET-01

Methods SHOULD expose the main decisions and steps. Authors MAY extract distracting details even when there is only one caller.

### MET-02

A method SHOULD receive the object when it needs several values and the specific value when it needs only one. Each argument MAY follow a different choice.

### MET-03

A private method that uses no instance member SHOULD be static.

### MET-04

Authors SHOULD handle an absent `Find` result with an explicit branch and use a successful `Get` result directly. Authors MUST name call results before passing them to a method or constructor, including awaited results. Direct property access and receiver chaining are outside this restriction. The following exceptions apply.

1. Simple technical factories MAY be inline when the name makes the value and unit clear.
2. Verified standard conversions MAY be inline. Parsing and custom mapping do not qualify.
3. Simple test observations MAY appear inside assertions. Tests MUST invoke the subject separately.
4. Verified framework expressions MAY follow the framework contract. Lambdas and expression trees have no blanket exemption.

For cases 1–3, the inner call MUST be free of business logic and identifiable side effects. It MUST NOT contain
another call, await, conditional expression or assignment. Reviewers MUST verify the type, overload and contract
and examine uncertain cases individually.

### MET-05

Authors SHOULD group related arguments by meaning and review responsibility at four or five parameters. Pagination MUST have its own object. There is no fixed parameter limit.

## 6. Naming

### NAM-01

Identifiers MUST follow the established project language. New Swedish business systems SHOULD use Swedish domain terms and English technical terms. Authors MUST preserve `å`, `ä` and `ö`.

### NAM-02

Names SHOULD be short and unambiguous. Authors SHOULD qualify a name when distinguishing versions or roles.

### NAM-03

Authors MAY use `config`, `args`, `min`, `max`, `temp` and `dto`. They SHOULD spell out `cancellationToken`, `database`, `context`, `repository` and `exception`.

### NAM-04

Simple lambdas MAY use the object's initial. Complex or nested lambdas SHOULD use full names.

### NAM-05

In Swedish domain code, Boolean properties SHOULD combine an English prefix such as `Is` or `Can` with the Swedish term.

### NAM-06

In that context, technical operations SHOULD use English verbs and business actions SHOULD use Swedish verbs.

### NAM-07

A few dependencies MAY use primary constructor parameters directly. Many dependencies SHOULD use an ordinary constructor and explicit private `readonly` fields. Private fields MUST use `_camelCase`. Mutable internal state MUST have explicit fields.

### NAM-08

Compound names SHOULD treat abbreviations as words, as in `BookingId` and `pdfUrl`.

### NAM-09

Collections SHOULD have plural names. When an item and collection share a Swedish context, the collection SHOULD carry the suffix `Lista`.

## 7. Variables, types and intermediate results

### VAR-01

Locals MUST use `var` wherever the type can be inferred. Object creation in that context MUST name the type after `new`.

### VAR-02

Local collections SHOULD use `var` with explicit construction. Where the type is already declared, authors SHOULD use collection expressions.

### VAR-03

Methods SHOULD return simple expressions directly and split complex ones into named steps.

### VAR-04

Constants SHOULD be private to the class. A cohesive group MAY occupy a dedicated static class.

### VAR-05

A clear, single-use comparison SHOULD remain inline even if it represents a business concept.

## 8. Conditions and control flow

### FL-01

Missing prerequisites SHOULD cause early exits. Simple guards with identical outcomes MAY be combined. Distinct responses MUST remain separate.

### FL-02

Branches and loops MUST enclose their bodies in braces, even for one statement.

### FL-03

Simple choices SHOULD use `?:`, with longer alternatives on separate lines. Complex choices SHOULD use early returns without redundant `else` branches. Authors SHOULD NOT nest conditional operators.

### FL-04

A single key with several result alternatives SHOULD use a switch expression.

### FL-05

Alternative values SHOULD use `is` with `or`. Ranges and multiple properties SHOULD use Boolean operators. A possibly absent object MUST be checked before dereferencing.

## 9. LINQ, iteration and collections

### LINQ-01

In-memory queries SHOULD use method syntax, separate independent filters into distinct `Where` calls and keep related bounds together.

### LINQ-02

Authors SHOULD name a selection when the task changes and keep related transformations together. A single-use chain MAY defer materialization to the end.

### LINQ-03

Multi-statement transformations SHOULD use `foreach` or a short `Select` calling a method. Authors SHOULD avoid long statement lambdas.

### LINQ-04

Loops SHOULD start from a named selection filtered on available values. Calls and lookups SHOULD occur inside the loop. Skipping an item MUST be permitted by the use case.

### LINQ-05

A simple call MAY occupy one line. Chains MUST place each method on its own line, including materialization.

### LINQ-06

Asynchronous repositories MUST expose materialized lists as `Task<IReadOnlyList<T>>`. They MAY build results in a local `List<T>`.

## 10. Domain models and business rules

### DOM-01

An object MAY evaluate its own state. Assessment and execution across objects SHOULD share an injected service when they form one responsibility. Comparison alone does not require a service.

### DOM-02

Relationships MUST reflect business semantics. Independent objects SHOULD use typed IDs. Closely related objects MAY be embedded. Independently edited children MUST use dedicated writes. Collections replaced as a unit SHOULD be synchronized in full.

### DOM-03

Recurring business operations SHOULD have one application service operation that loads, validates, revises and saves the model. Distinct caller responses MUST have distinguishable failures.

### DOM-04

Value objects MUST validate their own domain constraints at construction. Cross-field constraints MUST be assessed separately.

### DOM-05

Domain models and contracts between domain operations MUST distinguish ID types. Repositories MUST map primitive keys at the boundary. Comparisons MUST use IDs of the same kind.

### DOM-06

Values with distinct meaning, rules, recurring behavior or significant confusion risk SHOULD have a value object. Local calculations and unconstrained amounts MAY use primitives.

## 11. Records, value objects and API contracts

### TYP-01

Small models SHOULD use positional records. Larger models SHOULD use named `init` properties. Either MAY be sealed.

### TYP-02

Mandatory properties MUST be `required`, including Booleans, enums and collections requiring explicit input. Optional relationships MAY be omitted. Collections allowed to start empty MAY default to `[]`.

### TYP-03

Simple IDs SHOULD use a sealed record with a constructor and value property. A validated ID MAY use a readonly record struct if the design accounts for `default` bypassing construction.

### TYP-04

Projects using ValueOf SHOULD retain `From` and `Value`. Others SHOULD follow TYP-03 without introducing a package.

### TYP-05

API contracts MUST own their DTOs and enums and remain independent of the domain. Boundaries MUST map IDs and value objects explicitly to contract types or primitives.

## 12. Interfaces, dependencies and registration

### DI-01

Each service MUST have an interface, even with one implementation. Consumers MUST inject the interface. Implementations MUST reside in classes.

### DI-02

Repository reads and writes SHOULD share an interface until a concrete need justifies separation.

### DI-03

Calculations intrinsic to a value SHOULD live on that value. Independent, stateless calculations without dependencies MAY use a static class without an interface.

### DI-04

Authors SHOULD evaluate dependencies by shared responsibility. A split SHOULD reflect business tasks. A new service MUST perform a meaningful task beyond grouping dependencies.

### DI-05

Registration SHOULD use named business modules and explicit bindings. Coordination MUST occur where all participating projects can be referenced.

### DI-06

The layer defining a need MUST own the contract. Application code MUST NOT reference persistence or infrastructure implementations. Domain code MUST exclude application filters, pagination and storage concerns. API-11 governs client contracts.

### DI-07

Service and repository interfaces MUST be public and implementations internal. Each implementation project SHOULD expose a public registration method.

### DI-08

Files SHOULD be grouped by business area with subfolders added as navigation requires.

## 13. Duplication, reuse and generic code

### DRY-01

Distinct business flows SHOULD remain separate even when their steps look alike. Identical decisions MUST follow KF-05.

### DRY-02

Callers SHOULD compose independent operations explicitly instead of adding behavior flags. After a save, ASYNC-05 applies.

### DRY-03

Searches sharing items, count and pagination SHOULD use a common generic result type. Distinct requirements MAY use specialized results.

### DRY-04

Simple infrastructure steps SHOULD remain visible at the point of use. Authors SHOULD NOT introduce a base class solely to forward a call.

### DRY-05

Values SHOULD own intrinsic representations. Presentation MUST own view, print and export formats and MAY use a static formatter.

### DRY-06

Client methods SHOULD expose the HTTP call, interpretation and result. Independent headers and logging SHOULD use handlers. Operation outcomes MAY use decorators. Logging SHOULD avoid duplicating framework logs.

### DRY-07

Classes SHOULD favor composition. Natural specialization or framework requirements MAY justify inheritance.

### DRY-08

Helpers SHOULD group related operations under a name describing one responsibility.

### DRY-09

Authors SHOULD use framework clients directly. A concrete test need or business integration boundary MAY justify an abstraction.

## 14. Error handling and validation

### FEL-01

Business handling MUST depend on exception type. Failures needing different actions MUST have distinct types. Messages, codes, flags and details MUST NOT select the action, including in catch filters.

### FEL-02

Exceptions SHOULD carry typed read-only facts. Presentation MUST own wording and localization. Preview and execution MUST share rule definitions. A permission-only check MAY return a Boolean.

### FEL-03

Unexpected failures SHOULD propagate to central handling. Local catches SHOULD act, add context or translate at a boundary. Handlers MUST preserve causes and SHOULD avoid duplicate logging.

### FEL-04

Authors SHOULD validate at relevant boundaries and trust established internal contracts. Necessary argument checks SHOULD use a braced `if` and an appropriate exception.

### FEL-05

Clients SHOULD prevent known invalid actions. Servers MUST validate inputs and relationships and MAY report input errors together. Execution MUST recheck current business state in priority order and stop at the first business failure.

### FEL-06

Business exceptions MUST derive from a property-free abstract `BusinessException`. `NotFoundException` MUST derive directly from `Exception`.

### FEL-07

A boundary MAY translate an external failure via a catch filter only for an unambiguous cause. It MUST preserve that cause as `InnerException` and propagate ambiguous failures. Handlers MUST NOT fabricate causes or select user actions by inner exception. `KeyNotFoundException` is reserved for collection lookups.

### FEL-08

Components SHOULD own single-use messages. Shared text SHOULD be grouped by business area in presentation. Localization MAY use resources.

## 15. Null handling and compiler warnings

### NULL-01

Shared fallbacks SHOULD use `?.` and `??`. Absence requiring action SHOULD use an explicit branch.

### NULL-02

Types MUST express optionality. Projections SHOULD use `OfType<T>()` to retain present objects. Authors SHOULD NOT use `!` except for justified framework guarantees.

### NULL-03

Collections MUST be non-null and iterable even when empty.

### NULL-04

New projects MUST enable nullable references and append `nullable` to `WarningsAsErrors`. Existing projects MUST retain established settings and avoid new warnings.

## 16. Asynchronous work, parallelism and cancellation

### ASYNC-01

Asynchronous methods SHOULD use explicit `async` and `await`, including direct forwarding.

### ASYNC-02

Only the outermost boundary MAY offer a default cancellation token. Internal contracts MUST require and forward it wherever supported, subject to ASYNC-05.

### ASYNC-03

Work SHOULD start sequentially and favor batching. Concurrent work SHOULD have limits appropriate to the integration.

### ASYNC-04

Long computations and noncancelable operations SHOULD include explicit cancellation checks where work would otherwise continue.

### ASYNC-05

Each post-save operation MUST decide whether omission is acceptable. Optional work SHOULD forward caller cancellation. Required work MUST detach from it with `CancellationToken.None`. Durable recovery MAY require a transactional outbox.

## 17. Entity Framework Core and database access

### EF-01

A context MUST match its unit of work. Creators MUST dispose of factory-created contexts. Reuse MUST guard against saving unrelated pending changes.

### EF-02

Pure reads SHOULD explicitly use `AsNoTracking()`. Updates in one context SHOULD use normal tracking. Authors SHOULD verify configured defaults.

### EF-03

Repositories SHOULD materialize only required entities and map complete models in a separate static class. Independent children SHOULD load only for detail reads.

### EF-04

Partial views SHOULD project required fields directly. Repositories MUST NOT expose entities or `IQueryable`.

### EF-05

Dynamic queries SHOULD extend one query with an explicit condition per optional filter. Repeated or numerous filters MAY use a private method.

### EF-06

Uniqueness checks SHOULD use `SingleOrDefaultAsync`. Choosing one of several matches MUST use deterministic ordering. EF `FindAsync` MAY serve primary key lookups when tracked instances are acceptable.

### EF-07

Simple full updates SHOULD map the existing ID and all writable fields, call `Update` and save without reloading. Repositories MUST account for instances already tracked under that key.

### EF-08

Contracts MUST separate base models, details and writes. Saves MUST preserve independently edited children. Whole-collection replacement MUST synchronize additions and removals, including clearing on empty input. Deletions require separate handling.

### EF-09

Simple column rules SHOULD use attributes. Complex mappings SHOULD use separate configuration classes registered explicitly in `OnModelCreating`. Each constraint SHOULD have one definition.

### EF-10

Queries SHOULD start with LINQ. Repositories MAY use direct SQL for measured bottlenecks after comparing results and performance.

## 18. Architecture, layers and project structure

### ARK-01

Solutions SHOULD begin with layers. Projects SHOULD enforce concrete boundaries and follow established names or `Organization.System.Layer`.

### ARK-02

Presentation MUST use application service interfaces even for simple reads. It MUST NOT gain direct or transitive access to application internals or repository contracts. Separate startup code MAY reference implementations for registration.

### ARK-03

Authors MUST review exposed contracts and enforce boundaries through references and accessibility. They MAY add architecture tests or analyzers.

### ARK-04

Service calls SHOULD be infrequent and directional. Dependencies MUST NOT form cycles. Repeated cross-service calls SHOULD prompt an ownership review.

### ARK-05

Shared types SHOULD reside with the owner of the concept. Actual reuse MAY justify focused libraries.

## 19. Design patterns

### MÖN-01

Authors SHOULD choose the simplest readable flow and explain a pattern's benefit and learning cost before introducing it.

### MÖN-02

Reads and writes SHOULD share a cohesive service interface until demonstrated needs justify separate operations, services or handlers.

### MÖN-03

Callers SHOULD invoke named service interfaces directly and avoid routine mediation.

### MÖN-04

Simple variation MAY use a switch and named methods. Independent or complex variants with distinct dependencies MAY warrant Strategy.

### MÖN-05

Ordinary follow-up steps SHOULD remain explicit. Asynchronous or recoverable delivery SHOULD prompt an assessment of durable messages or jobs.

### MÖN-06

Construction SHOULD remain near use. Substantial creation logic MAY justify a factory.

## 20. API design and contracts

### API-01

HTTP endpoints SHOULD use MVC with `[ApiController]`. Controllers MUST delegate use cases and business rules to application services and limit themselves to HTTP and mapping.

### API-02

APIs SHOULD favor resource changes and MUST invoke the appropriate business checks. An operation with distinct evidence and a receipt MAY have a dedicated endpoint.

### API-03

Create, update and response contracts MUST be distinct. A readable field MUST NOT imply write permission.

### API-04

Standalone contract projects SHOULD group types by business area and add folders as needed.

### API-05

APIs SHOULD return DTOs or collections directly. Results MAY be wrapped to carry metadata.

### API-06

APIs MUST identify problems by stable `ProblemDetails.type` values. Clients MUST compare the full identifier per RFC 9457 §3.1.1 and translate known failures to client-owned exception types. They MUST NOT branch on human-readable text.

### API-07

Typed clients SHOULD use handwritten methods with injected `HttpClient` and visible response handling.

### API-08

Providers controlling both ends MAY distribute contracts alone or a ready-made client with contracts and exceptions according to consumer needs.

### API-09

Clients MUST inspect relevant error bodies before enforcing success. Documented absence MUST follow DB-08. Common translation MAY be extracted while retaining operation-specific decisions.

### API-10

Unknown problems MUST produce a distinct integration exception preserving HTTP status and problem type when available. Status alone MUST NOT imply a business cause.

### API-11

Clients MUST own their interfaces, API types, HTTP, serialization and error handling independently of callers. Callers MUST map both directions, including path IDs.

## 21. Blazor and Razor components

### BLZ-01

Components SHOULD start with markup and code together. They MAY use partial code-behind for clarity. State complexity SHOULD determine the need for a view model.

### BLZ-02

Authors MAY extract a component for cohesion, state, complexity or reuse. The user action SHOULD remain traceable.

### BLZ-03

Display components SHOULD receive parent data. Independent features MAY load and update through services. Components SHOULD avoid duplicate reads.

### BLZ-04

Parameters SHOULD convey a few values or one coherent object. View-specific structure MAY use a presentation model.

### BLZ-05

Generic selectors MUST report choices to their parent. Independent components MAY execute actions and report success. Refresh ownership MUST be clear.

### BLZ-06

Component names SHOULD combine the project's domain language with an English role suffix.

### BLZ-07

Each state MUST have one owner. View models SHOULD start passive and local. Complex coordination MAY justify an active model. Components MUST retain lifecycle and communication duties.

### BLZ-08

Local state MUST follow the component lifetime. Passive models SHOULD be constructed directly. Active models MAY use per-component instances with explicit disposal ownership.

### BLZ-09

Views SHOULD prioritize loading, error, missing result after completion, then data. Derived states SHOULD avoid redundant flags. Complex exclusive states SHOULD use one enum.

### BLZ-10

Independent data SHOULD load on initialization. Parameter-dependent loads SHOULD compare relevant inputs before reloading. Retries and post-save refreshes SHOULD be explicit. Identity changes MAY reset state with `@key`.

### BLZ-11

Overlapping loads MUST have distinct request identities, cancel superseded work and forward the new token. The view MUST remain valid before awaits. Every subsequent state change, including error and cleanup paths, MUST check identity. Disposal MUST invalidate and cancel loads. Each load MUST release its resources. Tests SHOULD cover late success and failure after returning to an earlier key.

## 22. Blazor forms, validation and saving

### FORM-01

Forms MUST own a separate mutable editing model that permits incomplete input and preserves original values.

### FORM-02

Editing MUST start from a fresh model, preserve drafts across rerenders and map validated values on save. Extensive or repeated mappings SHOULD use a static mapper.

### FORM-03

Ordinary updates SHOULD use `@bind-Value`. Follow-up work MAY use `@bind-Value:after`. Checks before acceptance SHOULD use explicit value and change parameters.

### FORM-04

Forms SHOULD follow established validation conventions or use DataAnnotations and `IValidatableObject`. Each rule SHOULD have one definition. Server validation MUST still apply.

### FORM-05

Field errors SHOULD appear beside controls. Long forms SHOULD add a linked summary. Unassigned business errors SHOULD appear at form level.

### FORM-06

Interactive forms SHOULD validate edited fields on blur and defer untouched errors until a save attempt. Saving MUST validate the full model. Related visible errors MAY update during correction.

### FORM-07

Invalid input SHOULD leave Save available. Validation MUST block invalid service calls and display errors. Unavailable or ongoing actions SHOULD disable Save independently of validity.

### FORM-08

Change tracking SHOULD use `EditContext.IsModified()`. When reverting must suppress warnings, forms MUST compare against an independent baseline with suitable equality semantics.

### FORM-09

Cancellation, record changes and navigation MUST protect unsaved work where supported. Unchanged forms SHOULD exit immediately. Users MUST confirm discard, retain input when continuing and reopen saved values after discard.

### FORM-10

Forms MUST disable Save and set a duplicate-submit guard before awaiting, then reset it in `finally`. Consequential duplicates MUST also have server protection.

### FORM-11

Views SHOULD reload after a save unless the outcome is complete or predictable. Rejection MUST preserve input. A confirmed save MUST establish a new baseline even if refresh fails. The UI MUST distinguish failures, preserve newer edits and retry only the failed read. An uncertain write MUST be verified before retry.

### FORM-12

Simple confirmations SHOULD use a shared service. Complex or stateful dialogs SHOULD have dedicated components.

### FORM-13

Local feedback SHOULD stay at the form. Notifications MAY span navigation. Obvious outcomes MAY omit confirmation. Important messages SHOULD remain available.

## 23. Razor markup, CSS and reusable components

### UI-01

Short tags SHOULD remain on one line. Complex tags SHOULD place one indented parameter per line and close on the last parameter line, following local conventions.

### UI-02

Views SHOULD combine semantic HTML structure with established library controls. Wrappers SHOULD provide a concrete benefit.

### UI-03

Common styles SHOULD be shared. Isolated CSS SHOULD serve component-specific needs. Runtime values MAY use inline styles.

### UI-04

Tables SHOULD keep headers and rows visible in markup. Shared behavior MAY use templates or declarative columns. Authors SHOULD avoid metadata-driven generation by default.

### UI-05

Standard field components SHOULD centralize labels, unique IDs, controls, errors, accessible associations and styles. Special fields MAY use explicit markup. Authors MUST verify associations and keep field order visible.

### UI-06

Authors SHOULD compose varying content, specialize cohesive features and group related settings before adding Boolean parameters. Unrelated flags SHOULD NOT be bundled.

## 24. Test strategy and scope

### TEST-01

Tests SHOULD cover normal behavior, blockers, their precedence and permitted effects. Risk SHOULD determine technical failure and cancellation coverage.

### TEST-02

Pure forwarding MAY be tested through a broader flow. Tests MUST exercise any added behavior.

### TEST-03

Tests SHOULD use real deterministic logic, substitute disruptive dependencies and exercise persistence through integration tests.

### TEST-04

Tests SHOULD verify observable results, state, errors and effects. Call order and counts SHOULD be asserted only when required.

### TEST-05

Tests SHOULD exercise private methods through public behavior without reflection or wider visibility. Intentionally internal types MAY use `InternalsVisibleTo`.

### TEST-06

Reviewers SHOULD use coverage to find missing scenarios and evaluate which faults assertions would detect. No fixed percentage applies.

### TEST-07

Authors MUST assess affected tests, cover changed behavior and practical regressions, run relevant tests and report gaps. Substantial new infrastructure SHOULD be weighed against its benefit.

## 25. Test structure, naming and readability

### TEST-08

New projects SHOULD use xUnit. Existing projects SHOULD retain their framework.

### TEST-09

Tests SHOULD retain established assertion conventions, including FluentAssertions. Otherwise they SHOULD use built-in assertions.

### TEST-10

Test names SHOULD follow local conventions or `Method_Scenario_ExpectedResult`, preserving `Async` and the project language.

### TEST-11

Tests SHOULD separate arrangement, action and assertions with blank lines and omit routine phase comments.

### TEST-12

The subject SHOULD have a role-specific name such as `service`.

### TEST-13

Tests SHOULD start with one class per production class. Large suites MAY split by feature or method and SHOULD avoid partial classes.

### TEST-14

Setup SHOULD make preconditions visible. Constructors MAY share common setup and factories MAY create complex inputs. Tests MUST NOT depend on each other.

### TEST-15

Each test SHOULD specify one coherent outcome. Multiple assertions MAY describe it. Whole-object comparisons SHOULD require meaningful equality across all compared values.

## 26. Test doubles, test data and parameterized tests

### TEST-16

Tests SHOULD use established mocks for simple responses and MAY use a handwritten fake for shared state.

### TEST-17

Tests MUST explicitly configure decisive responses and verify important effects. Incidental calls MAY be allowed where risk permits.

### TEST-18

Simple inputs SHOULD be constructed directly. Complex data MAY use valid factories and `with`. Scenario-specific values SHOULD remain visible and consistent.

### TEST-19

Inputs SHOULD use known IDs, dates and values. Generated cases MUST be reproducible.

### TEST-20

Variations of one rule SHOULD use theories with explicit expected outcomes. Complex rows MAY use `MemberData`. Distinct rules SHOULD use separate facts.

### TEST-21

Application services SHOULD obtain time via `TimeProvider`, convert to the business zone and pass explicit dates to rules. Tests SHOULD cover boundaries and differing local and UTC dates.

### TEST-22

Tests MUST verify the relevant exception type, contract facts and prohibited effects. Wording SHOULD be asserted only when contractual or testing presentation.

## 27. Integration and database tests

### TEST-23

Persistence tests SHOULD use a separate database with the production engine and provider. Authors MUST disclose substitutes and limitations. Local tests SHOULD use Podman where available.

### TEST-24

Schema tests SHOULD use normal deployment mechanisms and test fresh installations and upgrades separately. Upgrades MUST verify data preservation. `EnsureCreated` MAY serve deployment-independent cases.

### TEST-25

Tests MUST NOT rely on rollback for isolation. Only exclusive databases MAY be reset. Shared tests MUST scope records by run and test and clean up only their own data. Counts and paging need isolated selections.

### TEST-26

Setup SHOULD be independent of the operation under test. Authors MAY use a context, dedicated fixture or SQL for special states and repositories for full sequences.

### TEST-27

Consumer assertions SHOULD read through the repository. Storage assertions SHOULD use a fresh untracked context or SQL when mapping or tracking could mask defects.

### TEST-28

Tests SHOULD use the smallest scope that exercises the behavior and avoid repeating scenarios across layers.

### TEST-29

Order-sensitive tests MUST show the write sequence. An EF-08 regression test SHOULD verify both preservation of a later note and successful status update from an older model.

## 28. API tests and external integrations

### TEST-30

API tests SHOULD use HTTP through `WebApplicationFactory` and `HttpClient`. Flow tests SHOULD exercise real services and repositories with simulated external systems. Controller units MAY test local logic.

### TEST-31

Tests SHOULD reuse application registrations, override configuration first and use `ConfigureTestServices` where necessary. Production code MUST NOT branch for tests.

### TEST-32

Contract tests MUST verify consumer-visible status and relevant values. They SHOULD inspect raw JSON for names, types, formats and omissions. Large stable contracts MAY use snapshots.

### TEST-33

Service tests SHOULD replace the client interface. Client tests SHOULD exercise the real client with a simulated HTTP handler or server.

### TEST-34

Deserialization fixtures MUST be independent of the client DTO. Tests MAY serialize DTOs when wire representation is irrelevant.

### TEST-35

Tests SHOULD cover success, endpoint-specific errors and relevant technical risks. They MUST distinguish optional from required misses and verify preservation of unknown problem identifiers and statuses where applicable.

### TEST-36

Teams SHOULD assign responsibility for live integrations explicitly. Agent verification SHOULD default to local and simulated systems.

## 29. Blazor tests and UI verification

### TEST-37

Presentation tests SHOULD use units for logic, bUnit for components and Playwright for browser behavior.

### TEST-38

Tests SHOULD verify visible outcomes, available actions and relevant calls. Stale failures MUST NOT obscure a newer loading state.

### TEST-39

Browser tests SHOULD locate elements by role, accessible name or label. Stable test IDs MAY be used when necessary.

### TEST-40

Tests SHOULD expose actions and outcomes and scope repeated messages to their field. Shared flows MAY use a Page Object.

### TEST-41

Setup SHOULD use isolated database or API data, reserving UI setup for steps under test.

### TEST-42

Authors SHOULD maintain existing browser tests and extend them for critical flows, complex states and risks undetectable at lower levels.

### TEST-43

Authors SHOULD exercise changed views across relevant sizes, interactions, states, accessibility, keyboard and focus behavior, and inspect console errors. They MUST report blocked checks and retest fixes.

## 30. Regression tests, verification and agent authority

### TEST-44

Where practical, a regression test SHOULD fail for the intended reason before a fix and pass afterward. Authors SHOULD explain alternative verification.

### TEST-45

New feature tests MAY precede or follow implementation.

### TEST-46

Authors SHOULD identify existing failures, flag uncertain origins and continue independent work.

### TEST-47

Changed tests MUST retain unaffected guarantees. Authors MUST NOT weaken assertions solely to make tests pass.

### TEST-48

Authors SHOULD record intermittent failures and reproduce them alone and in context. They MUST disclose inconsistent results and MUST NOT mask them with retries.

### TEST-49

Verification SHOULD expand from focused tests to builds, units, integrations, UI, consumers and wider suites according to risk. Authors SHOULD justify limited coverage.

### TEST-50

Reports MUST identify verification gaps and distinguish new, existing and unresolved failures. Detail SHOULD match scope.

### TEST-51

Agents MAY independently use isolated local resources and synthetic data. They MUST check actual destinations, protect others' data and obtain explicit approval before any shared change, including indirect or temporary changes. Requests MUST identify action, environment and effect.

## 31. Comments and documentation in code

### DOK-01

Comments SHOULD explain non-obvious reasons near the decision and avoid repeating the implementation.

### DOK-02

Blank lines SHOULD group related steps. Distinct responsibilities SHOULD be extracted when the flow becomes unclear.

### DOK-03

Documentation SHOULD explain read scope, write scope and missing results. Public APIs SHOULD provide fuller caller contracts.

### DOK-04

Shared documentation SHOULD reside on the interface. Implementations MAY use `<inheritdoc />`.

### DOK-05

XML documentation SHOULD identify each actionable exception subtype and trigger with `<exception>`.

### DOK-06

A TODO MUST explain the limitation and removal condition and SHOULD link an available issue.

### DOK-07

Authors MUST NOT use `#region`, including in tests.

### DOK-08

Documentation SHOULD follow the established language and preserve identifiers. Swedish business systems SHOULD default to Swedish.

## 32. Code formatting

### FMT-01

C# MUST use Allman braces. JavaScript SHOULD use K&R. Single statements MUST retain braces.

### FMT-02

Indentation SHOULD use four spaces unless local conventions differ, including in JavaScript.

### FMT-03

Lines SHOULD stay within 120 characters. Readability MAY justify earlier or later wrapping.

### FMT-04

Short signatures SHOULD remain together. Wrapped signatures SHOULD break after the opening parenthesis, indent one parameter per line and close after the last.

### FMT-05

Calls SHOULD wrap according to their own complexity. Long or complex arguments SHOULD occupy separate lines.

### FMT-06

One short initializer assignment MAY stay compact. Multiple assignments SHOULD occupy separate lines.

### FMT-07

Object and collection initializers MUST omit trailing commas, including in multiline forms.

### FMT-08

Blank lines SHOULD separate control structures from adjacent statements in the same block. Related clauses such as `if` and `else` SHOULD remain together.

### FMT-09

A return following another statement in the same block MUST have a preceding blank line.

### FMT-10

Simple fields and properties MAY remain compact. Substantial or attributed members SHOULD be separated by blank lines with attributes attached.

## 33. Class structure, namespaces and files

### STR-01

Members SHOULD appear in this order — constants, static fields, private instance fields, constructors, properties, public methods, internal methods, private methods and nested types.

### STR-02

Public methods SHOULD precede helpers. Private methods MAY follow first-use order.

### STR-03

C# files declaring namespaced types MUST use one file-scoped namespace.

### STR-04

Explicit imports MUST precede the namespace with one blank line before the namespace.

### STR-05

Imports SHOULD sort `System` and its descendants first, then other imports alphabetically without blank lines between groups.

### STR-06

Projects SHOULD use implicit SDK imports and file-specific imports. Custom global imports SHOULD serve nearly universal dependencies.

### STR-07

Files SHOULD contain one type. Small, closely related models or DTOs MAY share a file.

### STR-08

Filenames SHOULD preserve the full type name including interface prefixes and Swedish letters. Conventional entry points, global imports and Blazor companion files MAY differ.

### STR-09

Properties SHOULD group IDs, business data, relationships, metadata and calculated values in that order.

### STR-10

Namespaces SHOULD follow the root namespace and folders. Authors MAY omit folders used only for sorting.

## 34. Type checks, return values and helper methods in C#

### CS-01

Type checks SHOULD bind values directly in an `is` pattern or `is not` guard.

### CS-02

Public results MUST have named types. Recurring concepts SHOULD use records. Small private local results MAY use named tuples.

### CS-03

Authors SHOULD reserve `out` for established technical Try patterns and MUST NOT use it to convey extra business results.

### CS-04

Extensions SHOULD serve technical operations or external types. Domain rules SHOULD stay on owned types and mappings SHOULD use static mappers.

### CS-05

Anonymous types SHOULD be confined to simple local tasks such as grouping and query parameters.

### CS-06

Methods MUST NOT declare local functions, including static ones. Authors MAY inline simple logic or extract a private method.

### CS-07

Only small private data structures used by one class SHOULD be nested. Independent behavior or additional consumers SHOULD lead to standalone types.

### CS-08

Interfaces MUST NOT contain implementations, including forwarding or compatibility logic. Default parameter values MAY be used subject to ASYNC-02.

### CS-09

Ambiguous arguments SHOULD be named, particularly Boolean literals. Repeated groups SHOULD prompt signature review. Independent flag-selected operations SHOULD be separated.

## 35. Working in existing codebases

### ARB-01

Authors MUST respect explicit project requirements and SHOULD distinguish established conventions from isolated examples. ARB-07 governs conflicts.

### ARB-02

Small fixes SHOULD retain local architecture. Naturally separate features MAY use the preferred architecture. Major choices SHOULD be discussed.

### ARB-03

Authors SHOULD review the whole affected method and preserve sound code.

### ARB-04

Authors SHOULD fix related defects, report unrelated issues separately and escalate serious problems immediately with evidence.

### ARB-05

Refactoring SHOULD match risk, with tests established first where warranted. Broader proposals SHOULD remain separate.

### ARB-06

Authors MAY choose an implementation for a requested outcome. They SHOULD discuss material concerns with explicit choices and MUST respect informed decisions.

### ARB-07

Agents SHOULD raise consequential feature choices as they arise. In broad refactoring they SHOULD defer dependent edits and group open decisions by location, rule, impact and recommendation. Independent work SHOULD continue. Serious issues MUST be raised immediately.

## 36. Dependencies, compatibility and technical decisions

### ARB-08

Authors SHOULD evaluate existing alternatives, maintenance, licensing and transitive dependencies before adding packages. They MAY decide minor additions and SHOULD discuss consequential ones.

### ARB-09

Upgrades SHOULD be limited to necessary compatible versions.

### ARB-10

Authors SHOULD avoid needless database and network work and measure before adding complexity. Optimizations MUST preserve duplicate and missing results.

### ARB-11

Internal contract changes SHOULD include all consumers. Temporary compatibility MAY support staged transitions.

### ARB-12

External transitions MUST account for consumers and deployment order. Authors SHOULD preserve compatibility, discuss breaking changes and coordinate migration or versioning.

### ARB-13

Authors MUST disclose every schema change and its impact and discuss destructive or substantial changes in advance. Routine local changes MAY proceed independently with synthetic upgrade verification. TEST-51 governs shared changes.

### ARB-14

Designs SHOULD meet current needs. Inexpensive accommodation of likely requirements MAY be included without speculative infrastructure.

### ARB-15

Authors MUST include necessary follow-up changes and SHOULD report independent improvements separately.

## 37. Git, implementation and collaboration

### ARB-16

Agents MUST obtain explicit authorization to commit. Commits SHOULD be cohesive, include relevant tests and preserve existing staged work.

### ARB-17

Agents MUST inspect status and diffs, preserve unrelated edits even in the same file and clarify conflicts. They MUST NOT reset or stash others' work.

### ARB-18

Agents SHOULD follow project workflow and stay on the current branch by default. They MAY suggest isolation. Creating a worktree, pushing or opening a pull request requires appropriate authorization for each action.

### ARB-19

Planning SHOULD match scope. Large efforts SHOULD record baseline, goals, dependencies, files, contracts, schema, steps, tests, risks and questions.

### ARB-20

Implementation MUST cover the entire use case across affected layers, tests, documentation and decisions.

### ARB-21

Authors SHOULD explain consequential choices, assumptions and costs and assess alternatives against consistent criteria.

### ARB-22

Authors SHOULD explain their reasoning, reconsider new evidence and correct mistakes. A question alone does not require a change.

### ARB-23

Reports SHOULD cover outcomes, checks, choices, deviations, database effects, open issues and uncertainty in proportion to scope.

### ARB-24

Permanent changes to this standard and dependent guidance MUST receive explicit approval. Project-specific exceptions MUST remain local.

## 38. Application and edge cases

Read related clauses together. A full base-model update (DB-06) preserves independently edited children
(DOM-02 and EF-08). A client translates HTTP failures (API-06) while its caller maps domain values (API-11).
A schema change calls for disclosure (ARB-13) and a shared environment also requires approval (TEST-51).

Use [EastGuard](https://github.com/East-Garden/EastGuard) to locate candidates for review.
Check exceptions and unmeasured behavior against the [review checklist](Review.md).

## Security considerations

Reviewers should check authorization and input validation at the server boundary, prevent unintended writes
and keep diagnostic details out of user-facing messages. Treat projects and build scripts as executable
code. Use isolated data when verifying changes.

## Normative references

- [EastGarden Readable Code Standard 1.0, Swedish edition](https://github.com/East-Garden/ReadableCodeStandard/blob/e116562fb12c8200048db0e34089590147654122/sv/Standard.md)
- [RFC 2119 · Key words for use in RFCs to Indicate Requirement Levels](https://www.rfc-editor.org/rfc/rfc2119)
- [RFC 8174 · Ambiguity of Uppercase vs Lowercase in RFC 2119 Key Words](https://www.rfc-editor.org/rfc/rfc8174)
- [RFC 9457 §3.1.1 · The type member](https://www.rfc-editor.org/rfc/rfc9457#section-3.1.1)
