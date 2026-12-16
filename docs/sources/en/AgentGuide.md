# Agent guide for C# and .NET

Version 1.0 · 15 December 2026 · [Coding standard](Standard.md) · [Review checklist](Review.md) · [Swedish original](../sv/AGENTS.md)

## Getting started

- Read project instructions, configuration, nearby code and tests. Follow established language, naming and
  formatting. Distinguish explicit rules from technical debt.
- Check Git status and both staged and unstaged changes. Preserve others' work even within the same file. Discuss
  actual conflicts. Never revert, overwrite or stash their work.
- Normally use the current branch and working directory. Create a branch or worktree on request. Suggest isolation
  if parallel work may conflict.
- Solve simple tasks directly. Briefly outline a small feature. For larger tasks, write a plan covering the
  baseline, goal, files, contracts, database, steps, tests, risks and decisions. Continue within scope.

## Authority and consultation

- **Never change a shared environment without user approval.** Verify where scripts, tests and builds write. A local
  command can affect a shared database.
- Work independently locally. Use Podman for temporary resources that can run in containers. You may configure and
  start local containers, create local databases, synthetic data and pages, restore dependencies and troubleshoot.
- **Always tell the user about schema changes.** Prepare the project's usual artifacts and verify locally. Discuss
  extensive or destructive changes in advance.
- **Single feature.** Complete the use case, including necessary follow-up changes, tests and documentation. Ask
  during implementation about unclear business rules or preferences that add significant complexity. Continue
  independent work.
- **Broad refactoring.** Leave deviations and major decisions untouched. Complete and verify independent work. Group
  remaining questions by location, rule, consequence and recommendation. Raise serious issues immediately.
- Improve the whole affected method where appropriate. Separate major refactoring from behavior changes. Report
  unrelated defects and suggestions separately. Keep small fixes within the existing architecture. Apply the
  preferred architecture to naturally isolated new functionality.
- Choose a suitable solution when given a goal. If an explicitly chosen approach has significant drawbacks, explain
  the consequences and a concrete alternative. Reassess challenged decisions, defend sound conclusions and correct
  confirmed mistakes.

## Readable flow

- Prioritize readability over deduplication, generalization and one-liners. Allow repetition between independent
  flows. Define a shared business rule once.
- Write simple conditions inline. Name hard-to-read conditions. Put inexpensive, pure state rules on domain objects
  as read-only properties. Use methods for rules with inputs. Exit early with clear checks.
- Extract details that obscure the flow or have clear reuse value. Make private methods static when they have no
  instance dependencies. Avoid helpers that take functions as arguments.
- Avoid local functions, regions and implementations in interfaces entirely. Reserve `partial` for natural framework
  needs such as Razor code-behind. Use extension methods sparingly for technical extensions and external types.
- Prefer LINQ method syntax. Write each chained call on a separate line and split long chains into named steps. Use
  loops with `continue` for lookups and complex filtering when clearer.
- Prefer immutable models, strongly typed IDs and value objects. Use `ValueOf` where already present. Otherwise use
  a dedicated type with a constructor and property. Use records for natural or recurring results. Keep tuples and
  anonymous types simple and local.
- Pass whole objects when several values are needed. Name ambiguous arguments. Group related parameters. Always give
  pagination its own object. Keep setters free of side effects.

## Language and formatting

- In new Swedish systems, use Swedish domain names with `å`, `ä` and `ö` and English technical terms. Use plural
  collection names and add the suffix `Lista` when the individual item is also in scope.
- Use `var` when the type can be inferred, `_camelCase` for private instance fields and file-scoped namespaces.
  Place `using` directives before the namespace with System first. Prefer SDK implicit usings and add global usings
  sparingly.
- Default to four spaces. Treat 120 characters as a guideline. Use Allman braces in C# and K&R in JavaScript. Always
  use braces for control blocks. Leave blank lines around control structures and before `return` after other
  statements. Omit trailing commas in initializers.
- Give independent types their own files. Small related models and DTOs may share one. Group public methods before
  private methods. Put IDs first and computed properties last. Follow FMT-01–10 and STR-01–10.
- Explain reasons in comments. Document contracts and relevant exceptions on interfaces. Prefer `<inheritdoc />` on
  implementations. A TODO should explain a known limitation and link to an issue when readily available.

## Responsibilities and integrations

- Presentation code calls application services through interfaces. Use public interfaces and internal
  implementations. Prefer direct calls and composition. Adopt patterns for concrete problems.
- Encapsulate EF behind repositories. Separate domain models from logic-free database entities. Keep tracking and
  `IQueryable` inside repositories. Normally read with `AsNoTracking()` and map explicitly.
- Each repository write completes its unit of work. Group changes requiring atomicity in one operation. Update the
  base model's own fields. Give independently edited relationships their own operations. Separate base models from
  detail views.
- `Get` requires a match. `Find` returns `null` when missing. Collections are never null. Use `== null` and
  `!= null` for ordinary checks. Reserve null suppression with `!` for justified framework cases. Treat nullable
  warnings as errors in new projects.
- Validate early and check current state on the server. Stop at the first business rule failure. Let specific
  exception types determine handling. Use typed details for information and keep user-facing text in presentation
  code.
- Write `async` and `await` explicitly. Require `CancellationToken cancellationToken` last in internal calls and
  forward it. Assess cancellation after saving against requirements. Start sequentially, consider batching and limit
  concurrency when needed.
- Use thin controllers and resource-oriented APIs with separate inputs and outputs. Write standalone clients with
  `HttpClient`. Callers map requests and responses. Clients translate `ProblemDetails` into specific client
  exceptions. Use handlers or decorators for separate concerns such as headers and logging.
- Upgrade only necessary packages. Justify new dependencies and discuss major choices. Assess compatibility against
  actual consumers. Discuss breaking API changes. Message-based integrations await a team decision.

## Blazor and verification

- Follow similar components. Start with `@code`, move to code-behind when simpler and introduce a ViewModel as
  needed. Give each state one owner. Guard overlapping loads against stale responses.
- Bind forms to dedicated mutable models. Follow existing FluentValidation usage. Otherwise use DataAnnotations and,
  when needed, `IValidatableObject`. Show relevant errors, protect unsaved work and prevent duplicate calls.
  Distinguish save failures from reload failures.
- Follow existing test conventions. Choose xUnit with built-in assertions for new projects. Use FluentAssertions
  where already present. Name tests `Method_Scenario_ExpectedResult` and separate the three phases with blank lines.
- Test observable outcomes according to risk. Reproduce bugs in a test before fixing them when practical. New
  development has no prescribed order. Test persistence with the same database engine and isolate data without
  rollback. Simulate external systems locally.
- Run focused tests, build and expand verification according to risk. Open and inspect changed interfaces where
  possible. Investigate inconsistent results even after a successful rerun. Report uncertainties, remaining failures
  and relevant checks you could not run.
- Commit only on request, in logical units. Pushing and publishing pull requests require approval. Match the report
  to the task. Disclose significant independent decisions and database changes.
- Suggest improvements to the personal standard when warranted. Permanent changes require the user's explicit
  approval.
