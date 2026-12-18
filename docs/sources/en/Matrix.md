# Initial Roslyn feasibility matrix · 15 December 2026

[Proposal](Proposal.md) · [Standard](https://github.com/East-Garden/ReadableCodeStandard/blob/main/en/Standard.md) · [Review checklist](https://github.com/East-Garden/ReadableCodeStandard/blob/main/en/Review.md) · [Current coverage](../../../src/EastGuard.Cli/Catalog/Rules.json)

This English edition records the original assessment of 262 headings and 271 IDs. Each row describes
the part of a decision that could be examined. Grouped IDs share an assessment. **A** covers direct
checks (15 IDs), **P** needs project conventions (22), **S** prompts review (134), and **M** needs
manual or other verification (100). Feasibility alone gives no assurance that a fix is safe.

## 1. Code flow and conditions

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| KF-01, KF-02 | M | Name what needs an explanation | Use context to judge readability and decide where names would help. |
| KF-03, KF-11 | S | Keep the flow coherent | Find custom helpers that take delegates. Review their purpose and the domain concepts involved. |
| KF-04, KF-05, KF-06 | M | Distinguish repeated expressions from repeated decisions | The same expression can represent different business decisions. |

## 2. Computed domain properties

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| KF-07, KF-08 | S | Expose state through a property | Find getters that write data or call methods. Check line breaks and assess the cost of each operation. |
| KF-09, KF-10 | S | Choose between a method and a separate rule | Flag clock access and I/O in getters. Assess the meaning of each part of the rule. |

## 3. Mutability and assignment

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| KF-12 | S | Prefer immutable objects | List mutable domain properties, excluding persistence entities. Assess the need for mutation. |
| KF-13 | S | Make assignments predictable | Find setters that write other fields and methods that only assign values. Indirect effects may be hidden. |

## 4. Database boundary

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| DB-01 | S | Always separate domain models from persistence entities | Match EF entities to domain types and locate computed properties. Review the purpose of their logic. |
| DB-02 | P | Encapsulate EF entirely behind repositories | Disallow EF symbols and storage types outside the designated persistence layer. Include generic return types. |
| DB-03 | S | Define the scope of each unit of work | Find scattered save calls. Review the intended transaction boundaries. |
| DB-04 | M | Combine common and model-specific repository methods | Assess which operations the model needs. |
| DB-05 | S | Have each repository write method complete its unit of work | Trace known write and save calls. Verify atomicity in an integration test. |
| DB-06 | S | Update the entire model by default | Compare fields and assignments with the permitted update model. Verify the persisted data. |
| DB-07 | M | Use last-write-wins by default | Business requirements determine how to handle concurrent updates. |
| DB-08 | S | Use Get and Find to indicate what happens when an object is missing | Check nullability, visible returns and exceptions against Get and Find semantics. Test error paths. |
| DB-09 | S | Name repository methods to describe their purpose | Find missing ById suffixes and overloaded lookups. Review other search keys. |

## 5. Methods and responsibilities

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| MET-01 | M | Use control flow to decide what belongs together | Assess whether details obscure the flow. |
| MET-02 | S | Choose arguments based on what the method needs from each object | Trace multiple arguments from the same object. Assess what the receiving method needs. |
| MET-03 | S | Mark private methods static when possible | Check private methods for instance dependencies. Allow cases that require instance binding. |
| MET-04 | S | Make control flow explicit and name intermediate results | Originally S. Since 18 December 2026 EastGuard uses P. Name results before calls and constructors. Verify technical, conversion, assertion and framework contracts and review uncertainty. |
| MET-05 | S | Group parameters by meaning | Require a known pagination type. Flag four or five parameters for review without imposing a maximum. |

## 6. Naming

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| NAM-01 | M | Follow the language of the codebase | Interpret domain terminology and established conventions in context. |
| NAM-02 | M | Clarify names when several objects need to be distinguished | Decide when short names need more detail. |
| NAM-03 | S | Use abbreviations selectively | Check abbreviations at word boundaries against the project glossary. |
| NAM-04 | S | Match lambda parameter names to expression complexity | Show short names in nested lambdas. Assess complexity in context. |
| NAM-05 | P | Combine English prefixes with Swedish domain terms | Check Boolean property names against permitted prefixes and exceptions. |
| NAM-06 | M | Choose verbs that reflect the operation | Determine whether the verb describes a technical or a business operation. |
| NAM-07 | S | Choose constructors and fields to suit the class | Check private field names and explicit storage of mutable state. Apply no fixed dependency count. |
| NAM-08 | P | Treat abbreviations as words in compound names | Check the casing of known abbreviations against the glossary. |
| NAM-09 | S | Use plural names and distinguish a collection from an individual item | Identify collections and items in the same scope. Swedish inflection requires a glossary or manual review. |

## 7. Variables, types and intermediate results

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| VAR-01 | A | Use var for local variables | Identify types that can be replaced with var without changing binding. Account for target-typed new. |
| VAR-02 | A | Choose collection syntax based on the declared type | Check local collections and typed initializers where collection expressions are supported. |
| VAR-03 | M | Return simple expressions directly | Decide whether returning directly or naming intermediate steps makes the code clearer. |
| VAR-04 | M | Place constants in the appropriate context | Decide whether a value should be a constant and where it belongs. |
| VAR-05 | M | Keep self-explanatory comparisons in the condition | Review the clarity of comparisons used only once. |

## 8. Control flow

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| FL-01 | M | Exit early when a prerequisite is missing | Assess when early returns and combined conditions simplify the flow. |
| FL-02 | A | Always use braces | Check conditional branches and loops, including single statements. Treat else if as a single branch. |
| FL-03 | S | Use the conditional operator for simple choices | Find nested conditional operators and else clauses after a return. Assess complexity. |
| FL-04 | S | Prefer switch expressions when one key determines the result | Identify alternatives that compare the same value and produce results. Assess side effects. |
| FL-05 | S | Match comparison syntax to the condition | Identify comparison patterns and the order of null checks. Check overloaded operators before making changes. |

## 9. LINQ, iteration and collections

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| LINQ-01 | S | Group conditions by meaning | Find query syntax and compound filters. Assess which conditions belong together. |
| LINQ-02 | S | Split the chain when the task changes | Show operations and materialization points. Identify where the task changes. |
| LINQ-03 | S | Choose between foreach and a separate method | Find multi-statement lambdas in Select. Choose a loop or method based on context. |
| LINQ-04 | S | Apply simple filters before a loop and perform lookups inside it | Find lookups inside filters. Check whether to skip exceptional cases and whether the source is in memory. |
| LINQ-05 | A | Place chained method calls on separate lines | Check the line of each chained LINQ call, including ToList. |
| LINQ-06 | P | Expose materialized repository lists as IReadOnlyList | Check that designated asynchronous repository contracts use Task<IReadOnlyList<T>> for materialized lists. |

## 10. Domain models and business rules

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| DOM-01 | M | Group rules and actions for the same task | Business requirements determine who evaluates a rule and who performs the action. |
| DOM-02 | M | Distinguish lifecycle from responsibility for updates | Review lifecycles, ownership and which relationships should be replaced in full. |
| DOM-03 | M | Centralize a recurring business operation in an application service | Identify the same business operation across use cases. |
| DOM-04 | S | Let value objects enforce their own validity rules | Find creation paths that bypass validation. Establish which values are valid. |
| DOM-05 | P | Use strongly typed identifiers | Require the correct ID type at configured domain and contract locations. Exclude storage and external DTOs. |
| DOM-06 | M | Assess the need for value objects by meaning, rules and risk of confusion | Consider semantics, special rules and the risk of mixing up values. |

## 11. Records, value objects and API contracts

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| TYP-01 | M | Choose a model's form based on its size | Use size and clarity to choose the record form. There is no general requirement to use sealed. |
| TYP-02 | P | Require callers to supply mandatory values | Check for required on explicitly mandatory properties, including Boolean values, enums and collections. |
| TYP-03 | S | Represent IDs without additional packages | Find uses of default for validated structs. Assess ID rules and type choice. |
| TYP-04 | P | Follow the project's choice of ValueOf | Check configured types for the project's ValueOf pattern or a constructor and property. |
| TYP-05 | P | Keep API contracts independent of the domain | Disallow domain references in contract projects. Check ownership of DTOs and enums. |

## 12. Interfaces, dependencies and registration

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| DI-01 | P | Give each service an interface | Require interfaces and injection through those interfaces for designated services, even with one implementation. |
| DI-02 | S | Start with one cohesive repository interface | Identify separate read and write interfaces. Review the reason for the split. |
| DI-03 | M | Place simple calculations where they belong | Decide which type or component naturally owns the calculation. |
| DI-04 | S | Assess numerous dependencies by how the service uses them | Show which methods use each dependency. Apply no fixed count limit. |
| DI-05 | S | Register dependencies by business module | Map registration calls to modules. Verify dynamic registrations separately. |
| DI-06 | P | Place the interface in the layer that owns its contract | Use a project role map to check contract locations and permitted project references. |
| DI-07 | P | Use public interfaces and internal implementations | Check public and internal accessibility and known explicit registrations in each project. |
| DI-08 | M | Organize by business area and subdivide as needed | Decide when a business area folder needs subfolders. |

## 13. Duplication, reuse and generic code

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| DRY-01 | M | Keep distinct business flows separate when only their structure is similar | Structural similarity alone does not justify sharing a flow. |
| DRY-02 | S | Let the caller combine independent operations | Find control flags. Assess whether the operations are independent. |
| DRY-03 | S | Reuse a common result model when the shape is the same | Find similarly shaped result types. Assess whether to share their contracts. |
| DRY-04 | S | Keep simple infrastructure code where it is used | Show base classes that forward calls. Assess their purpose. |
| DRY-05 | M | Place formatting with the owner of the format | Determine who controls the format. |
| DRY-06 | S | Separate technical concerns from the API operation | Find shared SendAsync helpers and client base classes. Identify independent technical concerns. |
| DRY-07 | S | Prefer composition over implementation inheritance | List inheritance relationships and dependencies. Assess whether a type is a natural specialization. |
| DRY-08 | M | Give helper classes a focused responsibility | Assess the cohesion of each helper class. |
| DRY-09 | M | Justify custom abstractions over framework classes | Assess specific testing needs and the value of the abstraction. |

## 14. Errors and validation

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| FEL-01 | S | Let the exception type determine how to handle a failure | Find decisions based on Message, error codes or details, including catch filters. Distinguish technical error translation. |
| FEL-02 | S | Separate error details from user-facing messages | Find direct display of Message and actions chosen by properties. Distinguish presentation from decision logic. |
| FEL-03 | S | Handle exceptions centrally unless local action is necessary | Find logging followed by a throw and lost inner exceptions. Assess the need for local handling. |
| FEL-04 | S | Validate at relevant boundaries and make checks explicit | Find repeated checks and alternative ways to throw exceptions. Assess their purpose. |
| FEL-05 | S | Catch input errors early and stop at the first business rule failure | Map checks and exits. Test the order of failures and changes in state. |
| FEL-06 | P | Use separate exception hierarchies for business rule failures and missing resources | Verify the declared exception hierarchies, abstract base class and custom properties. |
| FEL-07 | S | Translate technical errors at a clearly defined boundary | Find broad catch filters and decisions based on InnerException. Verify the exact technical cause. |
| FEL-08 | S | Place user-facing error messages according to their use | Locate strings and their owning layer. Assess usage and language requirements. |

## 15. Null handling and compiler warnings

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| NULL-01 | S | Use ?. and ?? for optional values | Suggest null operators when the fallback value is the same. Assess any special handling. |
| NULL-02 | S | Avoid the null-forgiving operator in ordinary application code | Locate null suppression and optional projections. Review framework guarantees. |
| NULL-03 | S | Return an empty collection when there are no items | Check nullable collections and known null returns. Test early exits and dynamic sources. |
| NULL-04 | P | Treat nullable warnings as errors in new projects | Read evaluated nullability and warning settings in new projects. Compare warnings with a baseline in existing projects. |

## 16. Asynchronous code, parallelism and cancellation

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| ASYNC-01 | A | Write async and await explicitly | Find concrete methods that simply forward a Task without async and await. Avoid mechanical rewrites. |
| ASYNC-02 | S | Require cancellationToken internally | Use a role map to check token placement, defaults and forwarding. Assess the actual cancellation boundary. |
| ASYNC-03 | S | Start sequentially and introduce parallelism when needed | Show parallel calls and loops. Verify the need and the integration's limits. |
| ASYNC-04 | S | Check for cancellation where work would otherwise continue | Find long loops without visible token checks. Identify suitable cancellation points. |
| ASYNC-05 | M | Decide when caller cancellation should stop applying | Business requirements determine whether to keep forwarding the token, decouple the work or ensure durable delivery. |

## 17. Entity Framework Core and database access

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| EF-01 | S | Match the context lifetime to the use case | Trace context creation and disposal. Assess the lifetime of the unit of work. |
| EF-02 | S | Mark read queries with AsNoTracking | Find read queries without AsNoTracking. Distinguish updates from reads and account for configuration. |
| EF-03 | S | Map complete models with a separate static class | Find mapping before materialization or outside the persistence layer. Check whether the model is complete. |
| EF-04 | S | Project directly when a read model needs only some fields | Find exposed IQueryable results and queries that load many fields. Review the data required. |
| EF-05 | S | Build dynamic search queries in steps | Find compound dynamic filters. Decide whether to extract a private method. |
| EF-06 | S | Select a match according to the purpose of the query | Find First calls without visible ordering. Review uniqueness requirements and how to handle duplicates. |
| EF-07 | S | Update with a fully mapped entity | Identify reloads, Update calls and mapping. Test tracking and verify that the update is complete. |
| EF-08 | S | Make the scope of updates explicit in the contract | Check the type boundary between the base model and its details. Test additions, removals and an empty selection. |
| EF-09 | S | Combine attributes with the Fluent API | Compare configuration classes with registrations and attributes. Assess complexity. |
| EF-10 | S | Use direct SQL for demonstrated performance problems | Locate direct SQL and identify its layer. Measure the performance gain. |

## 18. Architecture, layers and project structure

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| ARK-01 | S | Start with layers and add project boundaries when they serve a purpose | Compare the project graph and names with configuration. Assess the need for new boundaries. |
| ARK-02 | P | Route presentation code through application services | Check forbidden access from presentation, including transitive paths. Distinguish startup from components. |
| ARK-03 | S | Enforce boundaries with project dependencies and access modifiers | Check visibility and references. Review which types are exposed and why. |
| ARK-04 | S | Keep calls between application services infrequent and directional | Detect known cycles and call chains. Review ownership. |
| ARK-05 | M | Place shared types with the owner of the concept | Determining ownership and reuse needs requires domain knowledge. |

## 19. Design patterns

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| MÖN-01 | M | Start simple and consider patterns when they solve a problem | Weigh the structural cost against the actual benefit. |
| MÖN-02 | M | Keep reads and writes together until they need to diverge | Assess the need for separate read and write flows. |
| MÖN-03 | S | Call services directly | Find mediator calls and indirect service calls. Review their justification. |
| MÖN-04 | M | Choose a strategy based on the complexity of the variation | Consider how the behavior and dependencies vary. |
| MÖN-05 | M | Let delivery requirements determine how follow-up work runs | Assess delivery guarantees. The standard does not prescribe a message broker. |
| MÖN-06 | M | Construct objects directly until creation becomes a separate responsibility | Assess whether object creation has a distinct responsibility. |

## 20. API design and contracts

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| API-01 | S | Keep controllers thin | Check ApiController and direct dependencies. Review business logic. |
| API-02 | M | Start with resources and justify special operations | Treat resource selection and special operations as contract decisions. |
| API-03 | P | Use separate contracts for requests and responses | Compare request and response symbols for known operations. Require distinct types. |
| API-04 | S | Group contracts by business area | Compare folders with a map of business areas. Assess ease of navigation. |
| API-05 | S | Return results directly | Identify response wrappers. Review the need for metadata. |
| API-06 | S | Translate ProblemDetails into specific client exceptions | Find type comparisons, error message parsing and dependencies. Test different problem types with the same status. |
| API-07 | S | Write typed clients with HttpClient | Check for injected HttpClient instances and known client patterns. Assess clarity. |
| API-08 | M | Tailor distribution to consumer needs | Choose the package format based on consumer requirements. |
| API-09 | S | Start with explicit error handling for each operation | Review EnsureSuccessStatusCode calls before reading error details. Test Get and Find. |
| API-10 | S | Preserve information about unknown problem types | Identify the fallback branch and diagnostics. Test that the status and problem type are preserved. |
| API-11 | S | Keep the API client independent and let the caller map in both directions | Check contracts, references and type boundaries. Review both mappings. |

## 21. Blazor and Razor components

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| BLZ-01 | S | Match file structure to component size | Pair components with their code-behind files. Review size, lifetime and similar components. |
| BLZ-02 | M | Split off parts that have a clear responsibility | Review component responsibilities and overall clarity. |
| BLZ-03 | S | Let component responsibilities determine who loads data | Show repeated data calls in parent and child components. Assess their independence. |
| BLZ-04 | M | Choose parameters based on the information needed | Determine what information the component needs. |
| BLZ-05 | S | Separate selection from execution | Map callbacks and service calls. Test that the views update together. |
| BLZ-06 | P | Indicate a component's role with an English suffix | Match class names to configured component roles and permitted suffixes. |
| BLZ-07 | S | Start with a passive ViewModel | Identify writes to shared state and duplicate ownership. Assess the model's responsibilities. |
| BLZ-08 | S | Tie local state to the component's lifetime | Trace Scoped and Transient registrations and disposal. Check isolation between instances. |
| BLZ-09 | S | Derive simple loading states | Find multiple state flags and enums. Test the order in which states appear. |
| BLZ-10 | S | Reload when relevant inputs change | Show parameter-dependent loads in lifecycle methods. Assess when to reload and reset state. |
| BLZ-11 | S | Protect the view from stale responses | Find state changes after await. Test late responses, errors and repeated requests for the same ID. |

## 22. Forms, validation and saving

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| FORM-01 | S | Give each form its own mutable model | Use Razor analysis to connect EditForm to model types. Test that the original remains unchanged. |
| FORM-02 | S | Map when editing begins and when saving | Show reinitialization and mapping. Test re-rendering. |
| FORM-03 | S | Choose binding based on what a change should do | Inspect binding attributes with Razor analysis. Assess work before and after the change. |
| FORM-04 | S | Follow the project's validation pattern | Identify validation libraries. Test cross-field rules and server-side validation. |
| FORM-05 | M | Display errors where users can correct them | Review the view to assess error placement and usability. |
| FORM-06 | M | Match validation to the user's workflow | Test switching between fields, dependencies between fields and save attempts. |
| FORM-07 | S | Let users try to save and show what needs correcting | Inspect conditions that disable controls. Test invalid values and permissions. |
| FORM-08 | S | Detect unsaved changes with EditContext | Find IsModified calls and value comparisons. Test reverted changes and nested values. |
| FORM-09 | M | Protect unsaved work during navigation | Test cancellation, navigation, returning to the form and discarding changes. |
| FORM-10 | S | Prevent duplicate save calls | Find guards before await and resets in finally. Test duplicate requests on the server as well. |
| FORM-11 | M | Distinguish saving from refreshing the view | Test rejected, confirmed and uncertain writes. Test reload failures when newer edits exist. |
| FORM-12 | M | Choose the dialog based on its content | Review what the dialog needs to present. |
| FORM-13 | M | Match feedback to what users need to see | Review how visible the feedback is and how long it remains on screen. |

## 23. Razor markup, CSS and reusable components

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| UI-01 | S | Format parameters consistently | Use a Razor parser to check indentation and closing delimiters. Assess when multiple lines are needed. |
| UI-02 | M | Combine semantic HTML with the project's component library | Review semantics, library choices and accessibility. |
| UI-03 | M | Place CSS where it belongs | Assess CSS placement and necessity using evidence beyond C#. |
| UI-04 | M | Keep table content visible in the view | Review table responsibilities, repetition and readability. |
| UI-05 | S | Centralize recurring form field responsibilities | Check associations in Razor and the DOM. Review field order and special cases. |
| UI-06 | S | Handle variation through composition and specialization | Show the number of Boolean parameters. Review the sources of variation before adding more. |

## 24. Test strategy and scope

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| TEST-01 | M | Start with business behavior and expand coverage based on risk | Choose scenarios based on risk, past failures and business requirements. |
| TEST-02 | M | Cover simple forwarding methods in context | Assess whether existing tests already cover the forwarding behavior. |
| TEST-03 | M | Isolate what interferes with the scenario | Use the scenario to choose test boundaries and test doubles. |
| TEST-04 | S | Verify observable results | Find strict call verifications. Determine what the requirement covers. |
| TEST-05 | S | Test private methods through public behavior | Find reflection and changes to visibility. Review the testing rationale. |
| TEST-06 | M | Use code coverage to find overlooked scenarios | Review coverage data from test tools and assess which faults the tests can detect. |
| TEST-07 | M | Take responsibility for tests when changing code | Compare the changed behavior with the tests and the checks that actually ran. |

## 25. Test structure, naming and readability

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| TEST-08 | P | Choose xUnit for new projects | Check the testing framework against the project type and baseline. |
| TEST-09 | P | Follow the project's choice of assertions | Compare assertions and packages with the project's existing choices. |
| TEST-10 | P | Name each test after the method, scenario and expected result | Check the naming pattern and Async suffix against the target method and naming convention. |
| TEST-11 | S | Separate Arrange, Act and Assert with blank lines | Find phase labels and missing blank lines where the phases can be distinguished. |
| TEST-12 | S | Name the object under test by its role | Find uses of sut. Assess whether a role-based name is needed. |
| TEST-13 | S | Start with one test class per production class | Find partial test classes and how tests are distributed. Assess whether to split them. |
| TEST-14 | S | Make test preconditions visible | Find shared setup and base classes. Review test independence. |
| TEST-15 | M | Verify one coherent behavior per test | Assess whether the outcomes belong together and what kind of equality to check. |

## 26. Test doubles, data and parameterization

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| TEST-16 | M | Choose a test double based on the behavior to simulate | Assess the simulation and the consistency of its state. |
| TEST-17 | S | Verify important calls and choose strictness based on risk | Find implicit default responses and strict configurations. Assess the risk. |
| TEST-18 | M | Show what makes the test data relevant | Check data consistency against the scenario. |
| TEST-19 | S | Use predictable values | Find sources of randomness and clock dependencies. Review repeatability and intent. |
| TEST-20 | S | Parameterize variations of the same rule | Compare similar Fact tests and cases with many Boolean values. Determine whether they test the same rule. |
| TEST-21 | S | Determine the time in the application service and pass it to the rule | Find system clock access and time conversions. Test calendar boundaries. |
| TEST-22 | S | Verify the meaning of exceptions and the absence of unwanted side effects | Find broad exception assertions and text comparisons. Assess contracts and effects that must not occur. |

## 27. Integration and database tests

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| TEST-23 | S | Test persistence with the project's database engine | Compare the known provider with test configuration. Verify the actual destination separately. |
| TEST-24 | S | Create and upgrade the schema using the project's usual process | Find EnsureCreated. Review the deployment mechanism and test upgrades. |
| TEST-25 | S | Isolate test data without rollback | Flag rollback during test cleanup. Distinguish tests of transactions and verify isolation. |
| TEST-26 | M | Set up preconditions independently of the behavior under test | Choose how to create data based on the test's purpose. |
| TEST-27 | S | Choose assertions based on the question the test should answer | Find reads that use tracked entities. Determine which representation the test should verify. |
| TEST-28 | M | Use the smallest test scope that exercises the behavior | Choose the lowest test level that can verify the behavior. |
| TEST-29 | M | Show the full sequence when the order of writes matters | Review the order of operations and assertions in scenarios with multiple writes. |

## 28. API tests and external integrations

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| TEST-30 | S | Test your APIs over HTTP | Identify HTTP tests and direct controller tests. Review the appropriate test level. |
| TEST-31 | S | Reuse the application's registrations | Identify test-specific branches and duplicate registrations. Review configuration. |
| TEST-32 | S | Verify the contract the consumer sees | Identify shared DTOs in contract tests. Check JSON against requirements. |
| TEST-33 | M | Replace external dependencies at the appropriate level | Consider the test level and what needs to be simulated. |
| TEST-34 | S | Keep test JSON independent of the client's DTO | Identify responses created from client DTOs. Assess whether the test is meant to verify the representation. |
| TEST-35 | M | Choose failure scenarios based on contract and risk | Assess risk and exercise relevant error responses. |
| TEST-36 | M | Define responsibility for testing real external systems | Clarify team responsibilities outside code analysis. |

## 29. Blazor tests and UI verification

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| TEST-37 | M | Test at the level where the fault can be detected | Assess the appropriate level for UI tests. |
| TEST-38 | S | Verify what users see and can do | Identify tests tied to markup or internal state. Review the outcome for the user. |
| TEST-39 | S | Find elements by role, name and label | Find positional and CSS selectors. Assess semantic alternatives. |
| TEST-40 | M | Keep the user flow visible in the test | Check whether actions and assertions are easy to follow. |
| TEST-41 | M | Set up preconditions separately from the user's action | Assess which steps belong in the test flow. |
| TEST-42 | M | Maintain existing browser tests and extend them according to risk | Use risk and past failures to decide which scenarios the suite should cover. |
| TEST-43 | M | Verify changes in the running UI | Inspect the behavior in the live interface. |

## 30. Regression tests, verification and agent authority

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| TEST-44 | M | Reproduce the bug before fixing it when practical | Compare results before and after the fix. Confirm why the test failed. |
| TEST-45 | M | Choose the order of work freely for new development | New development has no prescribed order of work. |
| TEST-46 | M | Establish a baseline for existing test failures | Check test identities and historical results. |
| TEST-47 | M | Preserve the test's intended guarantees when a requirement changes | Compare requirements with the behaviors the test protects. |
| TEST-48 | M | Investigate inconsistent test results | Investigate differences between runs, the cause and whether the issue is reproducible. |
| TEST-49 | M | Expand test runs incrementally based on risk | Plan and run tests according to the actual risk of the change. |
| TEST-50 | M | Report verification in proportion to the task | Compare the report with execution data and remaining risks. |
| TEST-51 | M | Work independently on local tasks and obtain approval for shared environments | Require explicit authorization for shared changes and verify the actual target before writing. |

## 31. Comments and documentation

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| DOK-01 | M | Explain why a decision was made | Assess what information the comment adds. |
| DOK-02 | S | Use blank lines to group related steps | Find comments that label phases. Assess the flow. |
| DOK-03 | M | Document what callers need to know | Assess the caller's information needs. |
| DOK-04 | S | Document the contract on the interface | Compare XML documentation on interfaces and implementations. Account for local conventions. |
| DOK-05 | S | Document exceptions that affect how callers respond | Compare visible throws with exception tags. Assess which exceptions are part of the contract. |
| DOK-06 | S | Use TODO to describe a known technical limitation | Find TODO comments. Review the rationale, removal conditions and available references. |
| DOK-07 | A | Do not use regions | Identify region directives, including in test code. |
| DOK-08 | M | Follow the codebase's documentation language | Review the language and established terminology. |

## 32. Formatting

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| FMT-01 | A | Use Allman braces except in JavaScript | Check block brace placement in C#. JavaScript requires a separate tool. |
| FMT-02 | P | Use four spaces by default | Check C# indentation against local conventions or the four-space default. Check other languages separately. |
| FMT-03 | S | Use 120 characters as a guideline | Flag lines longer than 120 characters for review. Allow justified exceptions. |
| FMT-04 | S | Wrap method signatures according to length and complexity | Check the layout of signatures that already span lines. Assess when wrapping is needed. |
| FMT-05 | S | Format method calls according to argument complexity | Show multiline calls and complex arguments. Review readability. |
| FMT-06, FMT-07 | S | Format objects and collections without trailing commas | Check one assignment per line for multiple properties and check the last comma. Review compact single initializations. |
| FMT-08, FMT-09 | A | Separate control structures and return with blank lines | Check spacing around control structures and before return, accounting for blocks and connected branches. |
| FMT-10 | S | Keep simple classes compact | Check attribute placement and simple members. Review grouping. |

## 33. Class structure, namespaces and files

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| STR-01 | A | Group class members by kind | Check the prescribed order of known member categories. Skip uncategorized members. |
| STR-02 | S | Group public methods before helpers | Check directly that public methods precede private ones in a class. Assess the reading order of helpers. |
| STR-03 | A | Use file-scoped namespaces | Check namespace count and file-scoped form where a namespace applies. |
| STR-04, STR-05 | A | Place using directives before the namespace with System first | Check using placement, sorting and grouping, and the blank line before the namespace. |
| STR-06 | S | Use implicit usings and add custom global usings sparingly | Read implicit using settings and measure the use of global imports. Assess their purpose. |
| STR-07 | S | Start with one type per file | Find files containing multiple types. Account for small, closely related models and DTOs. |
| STR-08 | P | Name the file after the type | Compare file and type names. Allow known file roles and types permitted to share a file. |
| STR-09 | S | Order properties by meaning | Check that identifiers come first and computed properties last. Review the order of domain properties. |
| STR-10 | P | Follow the folder structure in namespaces by default | Compare root namespaces and folders. Allow configured exceptions for organizational folders. |

## 34. Type checks, return values and helpers

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| CS-01 | S | Combine type checks and assignment | Find separate type checks and casts. Review control flow. |
| CS-02 | S | Give natural and recurring results a dedicated type | Find tuples in public contracts and recurring results. Decide whether the result represents a natural concept. |
| CS-03 | S | Limit out parameters to established Try patterns | Find out parameters outside Try patterns. Review technical operations where failure is expected. |
| CS-04 | S | Use extension methods sparingly | List extension methods and ownership. Assess the technical justification. |
| CS-05 | S | Limit anonymous types to simple local needs | Show anonymous projections across multiple steps. Allow local grouping keys and SQL parameters. |
| CS-06 | A | Do not use local functions | Find all local functions, including static ones. |
| CS-07 | S | Nest only small private data structures | Find nested types with behavior or disallowed visibility. Review size separately. |
| CS-08 | A | Keep interfaces free of implementations | Find interface member bodies, including expression bodies and implemented accessors. Allow default parameter values in signatures without a body. |
| CS-09 | S | Name arguments whose purpose is hard to infer | Find unnamed Boolean literals and recurring combinations. Assess their meaning. |

## 35. Working in existing codebases

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| ARB-01 | M | Distinguish project rules from isolated code examples | Establish project requirements and conventions. |
| ARB-02 | M | Match architecture choices to the scope of the change | Assess the scope of the change and competing patterns. |
| ARB-03 | M | Review the entire affected method | Consider the method as a whole. |
| ARB-04 | M | Handle discovered defects according to their relevance to the task | Assess relevance, severity and scope. |
| ARB-05 | M | Match refactoring to risk | Assess risk and distinguish refactoring from behavior changes. |
| ARB-06 | M | Distinguish the desired outcome from an explicit implementation choice | Interpret the user's choices and goals. |
| ARB-07 | M | Time check-ins according to the scope of the task | Consult the user according to the assignment and the consequences of the decision. |

## 36. Dependencies, compatibility and technical decisions

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| ARB-08 | M | Be selective about new NuGet packages | Assess package benefits, licensing and authorization separately. |
| ARB-09 | M | Upgrade only packages required for the task | Use external tools to list package changes. Review their necessity. |
| ARB-10 | M | Assess costs where work takes place | Measure actual performance and verify behavior. |
| ARB-11 | M | Update internal contracts and their consumers together | Identify all consumers and confirm they can ship together. |
| ARB-12 | M | Plan external contract transitions around consumer constraints | Verify external consumers and deployment arrangements. |
| ARB-13 | M | Always notify the user of schema changes | Discuss the change, check data and test migrations. |
| ARB-14 | M | Start with current needs | Review current needs and requirements already agreed upon. |
| ARB-15 | M | Complete necessary follow-up changes and keep independent proposals separate | Identify which follow-up changes are necessary. |

## 37. Git, delivery and collaboration

| Rules | Class | Decision | Proposed check or judgment |
|---|---|---|---|
| ARB-16 | M | Commit only on explicit request | Verify the explicit request and review the contents of the commit. |
| ARB-17 | M | Preserve work in progress | Check Git status, intent and conflicts. |
| ARB-18 | M | Follow the project's workflow | Respect the scope of authorization for branching, pushing and publishing. |
| ARB-19 | M | Match planning to the size of the task | Decide whether a plan is needed and what it should cover. |
| ARB-20 | M | Complete the entire use case | Follow the use case through to a verified result. |
| ARB-21 | M | Explain technical choices in proportion to their consequences | Review the rationale and consequences. |
| ARB-22 | M | Reconsider the rationale when the user asks a question | Revisit the decision with the user. |
| ARB-23 | M | Report the outcome and remaining work | Review the delivery report and test results. |
| ARB-24 | M | Change the standard only with explicit approval | Permanent changes to the standard require explicit approval. |

## 38. Application and edge cases

Use these five combinations as test cases. Distinguish base models from relations, mutability by layer,
API mapping from error translation, schema changes from environment permissions, and local exceptions
from permanent standard changes. This guidance has no separate IDs.
