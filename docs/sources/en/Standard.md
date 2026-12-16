# Personal Coding Standard for C# and .NET

Version 1.0 · 15 December 2026 · [Swedish original](../sv/Personlig-kodstandard.md)

Make each use case easy to follow from top to bottom. Use types and visibility to control what code
may change and where it may persist those changes. Start with the project's instructions and affected
code. Discuss significant choices for a feature. During broad refactoring, finish independent work
and collect open choices for review. Changing this standard requires explicit approval under ARB-24.

## Chapters

| Chapters | Topics |
|---|---|
| [1–12](Standard-01-12.md) | Flow, properties, mutability, persistence boundaries, methods, naming, variables, conditions, LINQ, domain models, records and dependency injection |
| [13–23](Standard-13-23.md) | Reuse, exceptions, nulls, async, EF Core, architecture, patterns, APIs, Blazor, forms and markup |
| [24–38](Standard-24-38.md) | Test strategy, test code, integration, verification, documentation, formatting, structure, C# conventions, delivery and exceptions |

Use the [review checklist](Review.md) and [agent guide](AgentGuide.md) alongside the rules.
The [initial matrix](Matrix.md) indexes decisions by ID. The [live catalog](../../../src/EastGuard.Cli/Catalog/Rules.json)
records which parts EastGuard implements.

This English edition condenses explanations and examples. The Swedish original contains the complete examples,
interview references through section 20.24 and source links. Consult it for ambiguous cases.
The [English EditorConfig](../../../.editorconfig) uses the same settings as the [original template](../sv/.editorconfig).
Merge relevant settings into existing projects with care.
