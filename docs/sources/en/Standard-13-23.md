# Personal Coding Standard 1.0 · Chapters 13–23

English edition. Examples use generic names. The original standard governs interpretation.

## 13. Duplication, reuse and generic code

### DRY-01 · Keep distinct business flows separate when only their structure is similar

Keep closing and archiving separate even if both load, validate, copy and save an object. Accept substantial repetition if sharing obscures a flow. Line counts are irrelevant. Share identical decisions and operations under KF-04 through KF-06 and DOM-03.

### DRY-02 · Let the caller combine independent operations

Callers that need a confirmation after closing should call both services explicitly. Avoid adding a flag to the closing operation. Decide whether cancellation still applies after saving (ASYNC-05).

### DRY-03 · Reuse a common result model when the shape is the same

Use a generic `SearchResult<T>` with items, total count and pagination for searches sharing those needs. Specialize for distinct needs. Follow LINQ-06 for a list alone.

### DRY-04 · Keep simple infrastructure code where it is used

Repeat context creation in repository methods so the lifetime stays visible. Avoid a base class solely to forward the call.

### DRY-05 · Place formatting with the owner of the format

Put an intrinsic representation on the value object. Keep view, print and export formats in presentation, optionally in a static formatter.

### DRY-06 · Separate technical concerns from the API operation

Show the HTTP call, response interpretation and returned DTO in each client method. Use handlers for independent headers or logging and decorators for operation outcomes. Avoid generic `SendAsync<T>` helpers or client base classes for these tasks. Check existing `IHttpClientFactory` logging. HTTP 200 may precede invalid JSON, and 404 may be a normal lookup result.

### DRY-07 · Prefer composition over implementation inheritance

Compose classes through explicit dependencies. Inherit for natural specializations or framework requirements such as `DelegatingHandler`. Shared lines alone rarely justify inheritance.

### DRY-08 · Give helper classes a focused responsibility

Group related functions under a precise name such as `ReferenceNumberFormatter`. Avoid miscellaneous utilities.

### DRY-09 · Justify custom abstractions over framework classes

Use `HttpClient` directly. Introduce abstractions for concrete testing needs or business-facing integration contracts. Simulate `HttpMessageHandler` to test HTTP interpretation and replace the client interface to test callers. DI-01 applies to your own services.

## 14. Error handling and validation

### FEL-01 · Let the exception type determine how to handle a failure

Reuse suitable exceptions. Give failures requiring distinct responses specific types named for the event. Never branch business logic on exception messages, codes, flags or details, even in catch filters. See FEL-07.

### FEL-02 · Separate error details from user-facing messages

Prefer typed, read-only facts. Presentation owns wording and localization. Reserve `Exception.Message` for diagnostics. A caught type should already determine the action. Counts may determine pluralization. For permission alone a Boolean suffices. Share rule definitions between preview and execution.

### FEL-03 · Handle exceptions centrally unless local action is necessary

Let unexpected errors propagate. Catch locally to act, add context or translate at a boundary. Preserve the cause and avoid repeated logging. Across HTTP use the API contract (TYP-05).

### FEL-04 · Validate at relevant boundaries and make checks explicit

Trust types and established internal contracts where reasonable. Avoid repeated argument checks. Use an explicit braced `if` and an appropriate exception when necessary.

### FEL-05 · Catch input errors early and stop at the first business rule failure

Show known errors and prevent known prohibited actions. Validate requests and cross-field relationships on the server, reporting multiple input errors together where useful. MVC and Razor Pages binding can report parsing errors before validation. At execution, read current state and recheck business rules in priority order, throwing on the first failure. Concurrent writes remain possible (DB-07).

### FEL-06 · Use separate exception hierarchies for business rule failures and missing resources

Derive business exceptions from an abstract `BusinessException` with no additional properties. Derive `NotFoundException` directly from `Exception`. Catch specific subtypes as needed. A required `Get` may throw a resource-specific exception. An optional `Find` returns `null` (DB-08).

### FEL-07 · Translate technical errors at a clearly defined boundary

Use `catch when` for an external failure with exactly one business interpretation, such as a particular uniqueness constraint. Preserve the real cause as `InnerException`. Let ambiguous errors propagate and retain the technical meaning of connection failures. Never select user actions by inspecting inner exceptions. Invent no cause for a state check or empty query. Reserve `KeyNotFoundException` for collection lookups.

### FEL-08 · Place user-facing error messages according to their use

Keep one-off messages in the component. Group reused text in a static presentation class per business area. Use resources when localization warrants them.

## 15. Null handling and compiler warnings

### NULL-01 · Use ?. and ?? for optional values

Use `owner?.Team?.Name ?? "Unassigned"` for a shared fallback. Branch explicitly when absence requires action.

### NULL-02 · Avoid the null-forgiving operator in ordinary application code

Express optionality in types. Use `OfType<T>()` to keep present objects after projection. Reserve `!` for justified framework guarantees such as assignment before use.

### NULL-03 · Return an empty collection when there are no items

Keep collections non-null and directly iterable, including required collections under TYP-02.

### NULL-04 · Treat nullable warnings as errors in new projects

Enable nullable reference types and append `nullable` to existing `WarningsAsErrors`. Respect established settings elsewhere and introduce no new warnings.

## 16. Asynchronous work, parallelism and cancellation

### ASYNC-01 · Write async and await explicitly

Use `async` and `await` even for direct forwarding.

### ASYNC-02 · Require cancellationToken internally

Only the outermost application boundary may offer a default token on the caller's contract. Require and forward it internally wherever supported. A public repository interface still serves an internal role.

### ASYNC-03 · Start sequentially and introduce parallelism when needed

Start with sequential calls. Prefer batching for many items when available. Bound necessary concurrency according to the integration.

### ASYNC-04 · Check for cancellation where work would otherwise continue

Normally forward the token. During long computations or around noncancelable calls, use `cancellationToken.ThrowIfCancellationRequested()` at suitable points such as between iterations.

### ASYNC-05 · Decide when caller cancellation should stop applying

Decide per post-save step. Forward cancellation if omission is acceptable. Detach with `CancellationToken.None` if work must continue despite caller cancellation. Other failures remain possible. For recovery after process interruption, consider persisting the task alongside the change in an outbox.

## 17. Entity Framework Core and database access

### EF-01 · Match the context lifetime to the use case

Inject `DbContext` when its lifetime matches the unit of work. Consider `IDbContextFactory<TContext>` per operation in Blazor Server. The creator disposes factory-created contexts. Each writing repository method saves its work (DB-05). Guard against unintended pending changes in reused contexts.

### EF-02 · Mark read queries with AsNoTracking

Use explicit `AsNoTracking()` for pure reads. Use normal tracking for updates within one context. Verify the project's tracking defaults.

### EF-03 · Map complete models with a separate static class

Materialize only the entities required and explicitly map them in persistence. Fetch independently managed notes and attachments only for details.

### EF-04 · Project directly when a read model needs only some fields

Select necessary fields directly for lists and specialized views. Use EF-03 for complete models. Keep `IQueryable` and entities inside repositories.

### EF-05 · Build dynamic search queries in steps

Extend one query using an explicit `if` per optional filter. Extract a private filter method for many or repeated filters, preserving visible steps.

### EF-06 · Select a match according to the purpose of the query

Use `SingleOrDefaultAsync` to detect duplicates, deterministic ordering with `FirstOrDefaultAsync` to choose among several matches, and EF's `FindAsync` for primary keys when tracked instances are welcome. A repository's `Find` contract describes absence independently of the EF method.

### EF-07 · Update with a fully mapped entity

For full updates, statically map the existing ID and all writable values, call `Update` and save without reloading. Check for an already tracked instance with that key. The simple case excludes related objects.

### EF-08 · Make the scope of updates explicit in the contract

Separate base reads, details and writes by type. Persist only owned fields and relationships saved together. Test that saving status from an older view preserves a newly added note. For whole-collection replacement, synchronize additions and removals. Empty means clear. Handle deletions separately from `Update`.

### EF-09 · Combine attributes with the Fluent API

Use entity attributes for simple column rules and separate `IEntityTypeConfiguration<T>` classes for complex mappings. Make constraints and convention overrides clear, define each once and register configurations explicitly in `OnModelCreating`.

### EF-10 · Use direct SQL for demonstrated performance problems

Start with LINQ. For measured bottlenecks, consider SQL inside the repository and compare both results and performance.

## 18. Architecture, layers and project structure

### ARK-01 · Start with layers and add project boundaries when they serve a purpose

Start with layers. Split projects to enforce concrete boundaries. Follow existing names or use `Organization.System.Layer` for new projects. One possible dependency layout follows.

| Project | Direct references |
|---|---|
| Domain | None |
| Application.Abstractions | Domain |
| Application | Application.Abstractions, Domain and any directly used public client contracts |
| Persistence | Application and Domain |
| Infrastructure | Application and, as needed, Domain and clients |
| Presentation | Application.Abstractions and Domain when needed |
| Web | Presentation, Application, Persistence and optionally Infrastructure |
| Contracts | Independent of Domain and Application |
| Client | Contracts when distributed separately |

### ARK-02 · Route presentation code through application services

Route even simple reads through service interfaces accessible to presentation. Place repositories' interfaces and application-specific dependencies in Application. Avoid direct and transitive references to it from Presentation. Keep components separate from Web startup, which may need implementation references for registration.

### ARK-03 · Enforce boundaries with project dependencies and access modifiers

Inspect public contracts exposed by each new reference. Keep implementations `internal` (DI-07). An accessible repository interface can still bypass services. Let project structure support compiler enforcement. Architecture tests and custom analyzers are optional.

### ARK-04 · Keep calls between application services infrequent and directional

Allow justified one-way calls. Avoid cycles. Revisit ownership before adding repeated cross-service calls.

### ARK-05 · Place shared types with the owner of the concept

Place business date ranges in Domain and `Pagination` and `SearchResult<T>` with their service contracts. Extract focused libraries for actual reuse.

## 19. Design patterns

### MÖN-01 · Start simple and consider patterns when they solve a problem

Prefer the simplest readable flow. Consider patterns early for complex boundaries and shared technical behavior. Explain the specific benefit and learning cost before adding structure.

### MÖN-02 · Keep reads and writes together until they need to diverge

Start with one cohesive service interface per business area. Split read and write services or introduce commands, queries and handlers for demonstrated needs. A separate detail model alone rarely warrants CQRS.

### MÖN-03 · Call services directly

Call named service interfaces directly so readers can trace execution. Avoid routinely routing internal calls through a mediator.

### MÖN-04 · Choose a strategy based on the complexity of the variation

A `switch` and named methods may suffice. Consider Strategy when variants develop independently, require different dependencies or become hard to understand together.

### MÖN-05 · Let delivery requirements determine how follow-up work runs

Show ordinary steps explicitly. For asynchronous delivery to another system or recovery after interruption, assess durable messages or jobs under ASYNC-05. Messaging decisions remain open. Kafka and Hangfire are examples, with no default product choice.

### MÖN-06 · Construct objects directly until creation becomes a separate responsibility

Keep constructors and initializers near use. Consider a factory when creation involves substantial logic, such as recurring rules for valid initial values.

## 20. API design and contracts

### API-01 · Keep controllers thin

Use ASP.NET Core MVC with `[ApiController]`. Handle HTTP and map inputs and results in controllers. Delegate use cases and current business rules to application services.

### API-02 · Start with resources and justify special operations

Prefer resource changes with the API's chosen update format. Invoke business operations with their checks, avoiding direct status assignment to database entities. Consider a dedicated endpoint when an operation needs specific evidence and returns its own receipt.

### API-03 · Use separate contracts for requests and responses

Define distinct create, update and response types, plus operation-specific input types as needed. Exposing a field for reading grants no write permission.

### API-04 · Group contracts by business area

Start with a simple standalone contracts project (TYP-05). Add subfolders when navigation improves.

### API-05 · Return results directly

Return a DTO or collection directly. Wrap results when metadata such as total count is needed.

### API-06 · Translate ProblemDetails into specific client exceptions

Use `ProblemDetails` with stable `type` identifiers and typed details as needed. Compare the entire identifier under [RFC 9457, section 3.1.1](https://www.rfc-editor.org/rfc/rfc9457.html#section-3.1.1). Two HTTP 409 responses may indicate different obstacles. Translate each into a client-owned exception independently of application types. Branch by exception type, never by `title`, `detail` or message. Presentation can format typed facts.

### API-07 · Write typed clients with HttpClient

Write methods by hand with injected `HttpClient`. Keep calls and response handling visible. Separate headers and logging under DRY-06.

### API-08 · Tailor distribution to consumer needs

When controlling both ends, offer standalone contracts for consumers writing their own clients or a ready-made client package with implementation, contracts and exceptions.

### API-09 · Start with explicit error handling for each operation

Read relevant error bodies before `EnsureSuccessStatusCode()`. A documented miss returns `null` for `Find` while `Get` requires a match. Consider centralizing shared translations or extracting distracting complexity while retaining operation-specific decisions.

### API-10 · Preserve information about unknown problem types

Throw a specific integration exception for unknown problems. Preserve HTTP status and problem type for diagnosis. Status alone cannot establish a business cause.

### API-11 · Keep the API client independent and let the caller map in both directions

Even for one consumer, build the client independently. Use API request, response and path types in its interface. Own HTTP, serialization, deserialization and error translation there. Callers map both directions, including converting local IDs. Keep extracted mappers on the caller's side.

## 21. Blazor and Razor components

Follow comparable components. Deviate for concrete differences such as lifetime or state ownership.

### BLZ-01 · Match file structure to component size

Start with markup and `@code` together. Separate code-behind when clearer, allowing `partial` here. Introduce a ViewModel for state and logic complexity under BLZ-07. Markup length alone is insufficient. Preserve normal business rule ownership.

### BLZ-02 · Split off parts that have a clear responsibility

Complexity, cohesive responsibility, independent state or reuse can each justify extraction. Check that the user's action stays easy to trace.

### BLZ-03 · Let component responsibilities determine who loads data

Display components receive parent data. Independent features can load and update through services. Pass existing parent data where practical to avoid duplicate reads.

### BLZ-04 · Choose parameters based on the information needed

Pass a few individual values or a coherent object when multiple properties matter. Introduce presentation models for view-specific structure or interpretation.

### BLZ-05 · Separate selection from execution

A generic selector reports a choice and the parent decides what follows. Independent components may execute and report success. Assign refresh responsibility so parent and child agree.

### BLZ-06 · Indicate a component's role with an English suffix

Keep domain terms in the project's language (NAM-01). Typical role suffixes are `Page`, `Component`, `Form`, `Modal`, `Table` and `Select`.

### BLZ-07 · Start with a passive ViewModel

Keep local mutable state and computed display values in a passive model. Avoid mutating shared or domain objects. Let components orchestrate calls. Use an active model when separate testing and coordination simplify complex loading, saving and available actions. Keep lifecycle and component communication in the component. Give each state one owner.

### BLZ-08 · Tie local state to the component's lifetime

Create passive models directly. Construct active models with injected dependencies or use per-component transient instances consistently. Assign disposal responsibility. Scoped services can span a server circuit or WebAssembly application, and DI can retain disposable transients.

### BLZ-09 · Derive simple loading states

Show loading, error, missing result after completion, then data in priority order. Avoid duplicating an error message with a flag. Use one authoritative enum for complex, mutually exclusive states.

### BLZ-10 · Reload when relevant inputs change

Use `OnInitializedAsync` for parameter-independent data. Compare relevant values in `OnParametersSetAsync` before reloading. Handle explicit retries and post-save reloads separately. Use `@key` to reset local state with identity.

### BLZ-11 · Protect the view from stale responses

For overlapping loads, assign each request an identity, cancel the previous one, forward the new token and leave the view valid before awaiting. Check identity before changing data, errors or indicators after awaits, including catch and finally. Invalidate and cancel on disposal. Release resources when each load finishes. Test late success and failure across 123 → 456 → 123. Skip these safeguards where overlap is impossible.

## 22. Blazor forms, validation and saving

### FORM-01 · Give each form its own mutable model

Bind to a separate editor-owned model that allows incomplete input and preserves the original, even when fields match service inputs.

### FORM-02 · Map when editing begins and when saving

Create a fresh model when editing starts. Preserve drafts across rerenders. Build service input from validated fields on save. Map simple values inline and use a static mapper for extensive or repeated mappings.

### FORM-03 · Choose binding based on what a change should do

Use `@bind-Value` for ordinary updates, `@bind-Value:after` for follow-up work, or explicit `Value`, `ValueChanged` and optionally `ValueExpression` to check or transform input before accepting it.

### FORM-04 · Follow the project's validation pattern

Prefer DataAnnotations for fields and `IValidatableObject` for relationships. Follow established FluentValidation integration where present. Define each form rule once. Server checks still apply (FEL-05).

### FORM-05 · Display errors where users can correct them

Show field errors beside controls. Add a linked summary for large forms. Present unassigned business errors at form level.

### FORM-06 · Match validation to the user's workflow

In interactive forms validate edited fields on blur and all fields on save attempts. Delay untouched errors until then. Refresh visible errors during correction when useful. Field validation alone may miss relationships. Explicitly recheck a displayed end-date error when the start date changes if immediate feedback is needed.

### FORM-07 · Let users try to save and show what needs correcting

Keep Save available for invalid input. Validation blocks service calls and shows errors. Disable Save during saving or when the action is unavailable. Assess editing permission independently of validity.

### FORM-08 · Detect unsaved changes with EditContext

Use `EditContext.IsModified()` for change tracking. Reverting a value may leave it marked. Compare against an independent baseline if reverting must suppress warnings. Verify record equality for nested objects and collections.

### FORM-09 · Protect unsaved work during navigation

Apply one check to canceling, switching records and navigating away, including external navigation where supported. Leave immediately when unchanged. Otherwise confirm discard. Keep input when editing continues. After discard reopen from saved values.

### FORM-10 · Prevent duplicate save calls

Disable Save and guard `_isSaving` before the first `await`. Reset in `finally`. Add appropriate server protection when duplicates have serious consequences. Treat concurrent edits separately (DB-07).

### FORM-11 · Distinguish saving from refreshing the view

When staying on the page, normally reload after saving. Use a complete service response directly or update manually for simple, fully predictable changes. Preserve input after rejection. A confirmed save establishes a new baseline even if refresh fails. Report that distinction and retry only the read. Preserve newer edits. If the write outcome is uncertain, explain and verify it before retrying.

### FORM-12 · Choose the dialog based on its content

Use a shared service for simple confirmations, keeping decisions and actions together. Give complex or stateful dialogs and forms their own component, opened according to project conventions.

### FORM-13 · Match feedback to what users need to see

Show local feedback at the form. Use shared notifications across navigation. Omit redundant confirmation when results are evident. Keep important messages available for later reading.

## 23. Razor markup, CSS and reusable components

### UI-01 · Format parameters consistently

Keep short tags on one line. For complex tags put each parameter on a separate indented line, closing on the last parameter's line. Follow project conventions.

### UI-02 · Combine semantic HTML with the project's component library

Use semantic HTML for sections, headings and paragraphs. Use library controls, forms and dialogs for consistent behavior. Wrap components for concrete benefits such as shared accessibility.

### UI-03 · Place CSS where it belongs

Share colors, typography, layout and recurring patterns. Use isolated CSS only when component-specific rules exist. Reuse suitable utilities. Consider inline CSS for runtime values.

### UI-04 · Keep table content visible in the view

Write small specialized tables in HTML. Share loading, empty states and paging with header and row templates. Use supported declarative columns. Avoid generating whole tables from metadata by default.

### UI-05 · Centralize recurring form field responsibilities

Combine labels, unique IDs, controls, errors, accessibility attributes, validation and styling in standard field components. Special fields may use a layout wrapper or explicit markup. Verify associations and keep field choice and order visible.

### UI-06 · Handle variation through composition and specialization

Before adding Boolean parameters, identify what varies. Compose varying content, specialize cohesive features with their own rules, and group related settings such as pagination. Bundling unrelated flags preserves their complexity.
