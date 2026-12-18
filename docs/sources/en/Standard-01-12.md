# Personal C# and .NET coding standard 1.0 · Chapters 1–12

English edition. The original standard governs interpretation. Examples illustrate individual decisions.

## 1. Code flow and conditions

### KF-01 and KF-02 · Name what needs an explanation

Write simple conditions where you use them. Name just the parts whose meaning needs explanation.
For example, `meetsCancellationDeadline` explains a comparison with a time limit. A variable repeating
`!booking.IsLocked` would add little.

### KF-03 and KF-11 · Keep the flow coherent

Avoid private methods for individual conditions unless they express a central domain concept.
Extract details that obscure control flow, make a long method hard to read or serve a clear shared need.
Length alone is insufficient reason. Avoid helpers that take functions as arguments. Prefer LINQ
method syntax and split long chains into named steps when that improves readability.

### KF-04 to KF-06 · Distinguish repeated expressions from repeated decisions

Allow simple expressions to recur in decisions that can evolve independently. When callers must make
the same business decision, define the rule once, however simple it is. Place it on the domain object
if that object owns all the information the rule needs.

## 2. Computed properties on domain models

### KF-07 and KF-08 · Expose state through a property

Prefer a computed read-only property for an inexpensive, side-effect-free rule based solely on current
object state. Keep short expressions on one line. For longer ones, break after `=>` and put each
condition on its own line.

```csharp
public bool HasOutstandingPayment => PaidAmount < TotalAmount;

public bool CanBeCancelled =>
    Status == BookingStatus.Confirmed &&
    !IsLocked &&
    !HasOutstandingPayment;
```

### KF-09 and KF-10 · Choose between a method and a separate rule

Use a method if the calculation needs local variables or parameters. Pass the time explicitly for a
time-dependent decision. Give a subcondition its own property when it has independent business meaning,
as `HasOutstandingPayment` does above. Avoid properties that merely shorten expressions.
Keep external calls and expensive work out of getters.

## 3. Mutability and assignments

### KF-12 · Prefer immutable objects

Keep as much state immutable as possible. For an ordinary update, use `with` to create a revised
immutable domain model and pass it to the repository. Database entities may have public setters.

### KF-13 · Make assignments predictable

A setter should assign only its intended value. It must leave unrelated fields untouched and trigger
no other operations. Avoid methods that simply assign a field. Assign directly to mutable database
entities inside the repository. Never expose those instances to application code.

## 4. The database boundary

### DB-01 · Always separate domain models from persistence entities

Use distinct types even when the fields match. Database entities belong on the repository side.
Keep them free of business logic and computed properties, including combined names, simple calculations
and named status checks. The repository maps between storage and domain types.

### DB-02 · Encapsulate EF entirely behind repositories

Keep Entity Framework (EF), tracked entities, mapping and persistence inside the repository boundary.
Design contracts so the application can work without knowing the storage technology. Replacing EF
with Dapper, for example, should be possible behind the same boundary.

### DB-03 · Define the scope of each unit of work

Centralize responsibility for saving. Make it clear which changes belong together and will be persisted
together. Scattered save calls and widely accessible tracked entities risk saving an unrelated edit later.
Use code structure to restrict possible changes even for readers unfamiliar with local conventions.

### DB-04 · Combine common and model-specific repository methods

Give the repository operations for the domain model it serves. Use ordinary reads and updates where
appropriate. Add specialized operations for concrete needs.

```csharp
var updatedBooking = booking with { TotalAmount = newTotalAmount };

await _bookingRepository.UpdateBookingAsync(updatedBooking, cancellationToken);
```

### DB-05 · Have each repository write method complete its unit of work

Normally, each write method completes one unit of work. Success means the changes have been saved.
Keep `SaveChangesAsync` and similar storage details out of the application layer. When changes must
succeed or fail together, prefer one dedicated operation, such as confirming a booking and creating
its invoice in the same transaction. Introduce general transaction coordination only when recurring
needs justify the complexity.

### DB-06 · Update the entire model by default

Accept the revised domain model and write all its updatable fields. In DB-04, the caller changes one
value but the repository receives the whole model. It need not compare versions to select fields.
Make the write scope clear in method names and parameter types. Avoid accepting changes the method
deliberately ignores. Exclude independently edited children as described in DOM-02 and EF-08.

### DB-07 · Use last-write-wins by default

Introduce version checks or editing locks only for a concrete requirement. Two users starting with
the same version can overwrite each other's changes even if they edit different fields. Change
history, where available, can help detect overwrites after the fact. Discuss concurrency control when
needed. Locking on open is one possible approach. FORM-10 addresses repeated submissions and BLZ-11
addresses stale responses. Neither prevents concurrent edits by different users.

### DB-08 · Use Get and Find to indicate what happens when an object is missing

Implement only the lookup contracts needed. For any key, `Get` requires a match and throws an
exception if the object is missing. `Find` returns a nullable result and the caller handles `null`
explicitly. A technical failure must remain distinguishable from a missing result.

### DB-09 · Name repository methods to describe their purpose

Identify the object and operation, as in `SearchBookingsAsync`. Include the key even for ID lookups.
`GetBookingByIdAsync` and `GetBookingByReferenceNumberAsync` make the distinction visible at the
call site. Avoid relying on overloads alone.

## 5. Methods and responsibilities

### MET-01 · Use control flow to decide what belongs together

Keep the decisions and main steps visible. A private method can hide a distracting detail even with
one caller. For instance, keep the subject, message and recipient visible when sending a confirmation
and extract line formatting. If the class grows large or handles several message types, group related
formatters in a separate static class.

### MET-02 · Choose arguments based on what the method needs from each object

Pass the whole object when the method needs several of its values. Pass a single value directly
when appropriate. Combine these choices freely, as in `CreateConfirmationMessage(booking, customer.FirstName)`.
Decide separately whether the individual value needs a domain type.

### MET-03 · Mark private methods static when possible

Use `private static` when no instance member is needed. A method using an injected repository stored
in an instance field remains an instance method.

### MET-04 · Make control flow explicit and name intermediate results

Prefer an explicit `if` for an absent `Find` result. Use a successful `Get` result directly.
Give the result of a method call a descriptive name before passing it to another method or a
constructor. Each business step must be understandable on its own, including awaited calls.
A self-explanatory property may be passed directly. Receiver chaining alone is outside this rule.

```csharp
var customer = LoadCustomer(id);
var invoice = CreateInvoice(customer);

await SendInvoiceAsync(invoice, cancellationToken);
```

Both `CreateInvoice(LoadCustomer(id))` and `SendInvoiceAsync(await CreateInvoiceAsync(id), token)`
hide a step. Four exceptions apply.

1. Simple technical factories whose names explain the value and unit, such as `TimeSpan.FromSeconds(10)`
   and `DateOnly.FromDateTime(DateTime.Today)`.
2. Verified standard conversions, such as parameterless `ToString()` on an integer. Parsing and custom
   mapping do not qualify.
3. Simple test observations directly in assertions, such as `Assert.Equal(id, Assert.Single(results))`,
   `Assert.Empty(Fake.GetCalls(repository))` and `Assert.NotNull(Assert.IsType<Customer>(result))`.
   Call the method under test separately before asserting its result.
4. Verified framework expressions such as `A.CallTo(() => repo.Save(A<int>.That.Matches(x => x == id)))`.
   Apply the framework's contract. This gives no general exemption to lambdas or expression trees.

For exceptions 1–3 the inner call must have no identifiable side effects or business logic and contain
no further calls, awaits, conditional expressions or assignments. Verify the type, overload and contract.
Review uncertain cases. Tests and external libraries have no general exemption.

### MET-05 · Group parameters by meaning

Use positional arguments for a few clear values. Name ambiguous arguments under CS-09. Group related
values in their own object. Always give pagination a separate object, even with one filter.
At four or five parameters, review the method's responsibility and possible groupings. There is no
fixed maximum. Avoid artificial groupings just to reduce the count.

## 6. Naming

### NAM-01 · Follow the language of the codebase

Follow the project's established language. In a new project with Swedish business terminology,
use Swedish domain terms and English technical terms. Preserve the letters `å`, `ä` and `ö` in
Swedish identifiers. English domain examples here illustrate projects using English names.

### NAM-02 · Clarify names when several objects need to be distinguished

Start with a short, clear name such as `booking`. If a second version appears, call it `updatedBooking`.
Avoid routine qualifiers such as `existing` when the name is already unambiguous.

### NAM-03 · Use abbreviations selectively

In your own identifiers, `config`, `args`, `min`, `max`, `temp` and `dto` are acceptable. Spell out
`cancellationToken`, `database`, `context`, `repository` and `exception`.

### NAM-04 · Match lambda parameter names to expression complexity

The object's initial can suffice in a simple LINQ expression. Use full names in complex expressions,
especially when several objects appear at different nesting levels.

### NAM-05 · Combine English prefixes with Swedish domain terms

In Swedish domain code, prefix Boolean properties with English words such as `Is` and `Can`.
Keep the Swedish business term after the prefix.

### NAM-06 · Choose verbs that reflect the operation

In the same context, use English verbs such as `Get`, `Create` and `Update` for technical operations.
Use Swedish verbs for business actions. Both can occur in the same flow.

### NAM-07 · Choose constructors and fields to suit the class

For a few injected dependencies, a primary constructor with direct parameter access is fine. For
many dependencies, prefer an ordinary constructor and explicit private `readonly` fields.
Use `_camelCase` for private fields. Mutable internal state always needs an explicit underscored
field, including in classes with primary constructors.

### NAM-08 · Treat abbreviations as words in compound names

Use forms such as `Id`, `BookingId`, `ApiUrl` and `PdfUrl`. Local examples include `bookingId` and `pdfUrl`.

### NAM-09 · Use plural names and distinguish a collection from an individual item

Use plural names for collections. In Swedish code, add the suffix `Lista` to the collection when
an individual item appears in the same context. This also distinguishes words with identical
singular and plural forms.

## 7. Variables, types and intermediate results

### VAR-01 · Use var for local variables

Use `var` wherever the compiler can infer the type, including primitives and method results.
When creating an instance, put the type after `new`.

### VAR-02 · Choose collection syntax based on the declared type

For a local, write `var bookings = new List<Booking>()`. When the type is already declared, use a
collection expression, as in `public IReadOnlyList<Booking> Bookings { get; init; } = []`.

### VAR-03 · Return simple expressions directly

Return an expression directly when the processing is easy to follow, including simple filtering and
sorting. Divide complex expressions into named steps that explain the selections and calculations.

### VAR-04 · Place constants in the appropriate context

Consider what the value represents. When a constant is warranted, prefer a private class-level
constant. A cohesive group of related constants may belong in a separate static class.

### VAR-05 · Keep self-explanatory comparisons in the condition

Leave a clear one-off comparison inline even when it represents a business concept.

## 8. Conditions and control flow

### FL-01 · Exit early when a prerequisite is missing

Combine simple conditions that lead to the same early return. Check conditions separately if they
are hard to follow together or require different handling.

### FL-02 · Always use braces

Enclose branches and loop bodies in braces, including a single `return`, `throw`, `break` or `continue`.

### FL-03 · Use the conditional operator for simple choices

Use `?:` for simple expressions, especially when choosing between value types. Keep short expressions
on one line and put longer alternatives on separate lines. For complex choices, use an early return
in an `if` and continue without an `else`. Avoid nested conditional operators. A private method with
early returns can clarify priority when several conditions determine a value.

### FL-04 · Prefer switch expressions when one key determines the result

Use a `switch` expression when comparing one value with multiple alternatives that each yield a result.

### FL-05 · Match comparison syntax to the condition

Prefer `status is Status.New or Status.Active` for alternative values and `count >= 1 && count <= 100`
for ranges. Use ordinary Boolean operators to test multiple properties. Check `booking != null` first
when the object might be missing.

## 9. LINQ, iteration and collections

Use LINQ method syntax. These examples assume in-memory collections.

### LINQ-01 · Group conditions by meaning

Use separate `Where` calls for independent filters. Keep related conditions together, such as the
lower and upper bounds of the same date range.

### LINQ-02 · Split the chain when the task changes

Name the initial selection. Keep related projection, deduplication and sorting in one chain.
If the intermediate result feeds only the next step, materializing the final result is sufficient.

```csharp
var confirmedBookings = bookings.Where(b => b.Status == BookingStatus.Confirmed);

var customers = confirmedBookings
    .Select(b => b.Customer)
    .OfType<Customer>()
    .DistinctBy(c => c.Id)
    .OrderBy(c => c.LastName)
    .ThenBy(c => c.FirstName)
    .ToList();
```

### LINQ-03 · Choose between foreach and a separate method

For transformations with several statements, choose a clear `foreach` or a short `Select` calling a
private method. Consider the complexity of the caller. Extract calculations that obscure its flow.
Avoid long multi-statement lambdas in `Select`.

### LINQ-04 · Apply simple filters before a loop and perform lookups inside it

Filter directly available values in a named step before `foreach`. Perform filters requiring method
calls or object lookups in the loop. Use `continue` to skip an item only when the use case permits
it, including when a lookup fails.

### LINQ-05 · Place chained method calls on separate lines

A simple single call fits on one line. Put each method in a chain on its own line, including `ToList`.

### LINQ-06 · Expose materialized repository lists as IReadOnlyList

Use `Task<IReadOnlyList<T>>` for asynchronous repository methods returning materialized lists.
A local `List<T>` may be used to build the result.

## 10. Domain models and business rules

### DOM-01 · Group rules and actions for the same task

A rule based solely on an object's state can live on that object. When several objects are involved
and assessment and execution form one responsibility, prefer an injected service. For example, an
assignment service can reuse the same eligibility rule for previews and actual assignments.
Comparing two objects alone does not justify a service.

### DOM-02 · Distinguish lifecycle from responsibility for updates

Model relationships according to the business domain. Database relationships alone cannot determine
the design.

| Relationship | Starting point |
|---|---|
| An object with an independent lifecycle | Use a typed ID. Fetch separately in the application layer when needed. |
| Closely related domain objects | Consider including the related object directly in the model. |
| A child edited independently | Include it in a composite detail view. Use dedicated operations for changes. |
| A collection always replaced in full | Include it in the update model and synchronize it on save. |

A note may depend on its parent throughout its life yet have its own create and update operations.
Use a flat base model for the parent's fields and a composite read model for details. Keep relationship
semantics independent of result size. If repeated lookups cause measurable problems, introduce a
use-case-specific operation such as fetching several IDs in one call.

### DOM-03 · Centralize a recurring business operation in an application service

Give callers one operation for a recurring business action. The service loads the model, checks the
domain rule, creates a new version with `with` and asks the repository to save it. This keeps callers
from duplicating knowledge of which values change together. One failure type can suffice when callers
handle all obstacles alike. Use specific exceptions when different responses are needed, as in
FEL-01, FEL-05, TEST-01 and TEST-22.

### DOM-04 · Let value objects enforce their own validity rules

Validate a value such as a reference number at construction. The domain model can then expose a typed
`init` property and support `with`. Obtain actual format requirements from the domain. A nonblank check
alone establishes no format. Evaluate cross-field rules such as status and completion date separately.

### DOM-05 · Use strongly typed identifiers

Use distinct ID types in domain models and method contracts so the compiler catches mix-ups. Compare
IDs of the same kind. For example, compare the user's role ID with the assigned role ID. Map primitive
database keys to typed domain IDs at the repository boundary.

### DOM-06 · Assess the need for value objects by meaning, rules and risk of confusion

Start with a value object if the value has its own business meaning, requires validation, owns recurring
formatting, normalization or calculations, or carries a significant risk of confusion with another value
of the same primitive type. A local calculation need not have its own type. Ordinary numbers can represent
percentages and amounts when appropriate. Check the domain for special rules.

## 11. Records, value objects and API contracts

### TYP-01 · Choose a model's form based on its size

Prefer positional records for small models with a few clear parameters. Use named `init` properties on
larger records to make assignments clear at construction. There is no general preference for or against
`sealed`.

### TYP-02 · Require callers to supply mandatory values

Mark mandatory properties `required`, including Boolean and enum properties, even if the caller chooses
the default value. Optional relationships may be omitted. A collection allowed to start empty can use
`= []`. Require explicit input with `required` when the caller must provide the collection.

### TYP-03 · Represent IDs without additional packages

Prefer a simple `sealed record` for IDs without special rules, such as `public sealed record BookingId(int Value)`.
Construct it directly and read its property. For an ID with explicit rules, a `readonly record struct`
with constructor validation is an option. Account for `default(BookingId)` bypassing a struct constructor
and potentially yielding zero.

### TYP-04 · Follow the project's choice of ValueOf

Be selective about new dependencies. If the project already uses ValueOf, follow its pattern with
`From` for construction and `Value` for access. Otherwise use a constructor and property under TYP-03.

### TYP-05 · Keep API contracts independent of the domain

The contract layer owns its DTOs and enums. Represent IDs and value objects with contract-specific
types or primitives. Map explicitly at the boundary. Contracts must be usable without referencing
the domain layer.

## 12. Interfaces, dependencies and registration

### DI-01 · Give each service an interface

Define an interface for each service you write, even with one implementation. Inject services through
their interfaces. Place all method implementations in classes. Interfaces contain contracts only.

### DI-02 · Start with one cohesive repository interface

Keep reads and writes in one repository interface until a concrete need justifies a split, such as
restricting several consumers to read-only operations through the methods they can call.

### DI-03 · Place simple calculations where they belong

Put calculations closely tied to a value object on that object. A date range can compute the difference
between its endpoints, giving zero days for equal dates. Place independent, stateless calculations without
external dependencies in a static class. DI-01 does not require an interface for such a class.

### DI-04 · Assess numerous dependencies by how the service uses them

Review which dependencies work together and which tasks they support. Keep the service intact for one
coherent responsibility. Split by business area when groups of methods have distinct responsibilities.
Group dependencies into a new service only when it performs a meaningful shared task. Give that service
an interface under DI-01. Count alone cannot decide the split. See NAM-07 for explicit fields.

### DI-05 · Register dependencies by business module

Use named registration methods so startup code makes each module visible. Register services and their
implementations explicitly within each module. Coordinate registrations across projects at a location
permitted to reference them all.

### DI-06 · Place the interface in the layer that owns its contract

The layer defining a need owns its contract. The application defines its operations, persistence needs
and application-specific integrations. The API client owns its own interface under API-11. Split contracts
across projects when required to keep repository interfaces out of reach of presentation code.

| Contract | Interface project | Implementation project |
|---|---|---|
| Use case | `Application.Abstractions` | `Application` |
| Storage | `Application` | `Persistence` |
| Application-specific email service | `Application` | `Infrastructure` |

`Persistence` and `Infrastructure` reference `Application` for the contracts they implement. Keep the reverse
references out of `Application`. Keep search filters, pagination, EF and other application or technical
dependencies out of the domain. Add an abstractions project when consumers need independent access or
project boundaries require it. Standalone API contracts under TYP-05 serve a separate purpose.

### DI-07 · Use public interfaces and internal implementations

Declare service and repository interfaces `public` and concrete implementations `internal`. Each project
registers its internal classes through a public registration method. Callers use the interfaces.
The startup project can coordinate module registration while presentation remains separate under ARK-02.
Registration names and lifetimes such as `AddScoped` are illustrative.

### DI-08 · Organize by business area and subdivide as needed

Start with one folder per business area. Add only the subfolders needed when the number of files makes
navigation difficult.
