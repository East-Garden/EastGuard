---
name: eastguard
description: Apply the EastGarden Readable Code Standard 1.0 when writing, refactoring or reviewing C#/.NET and Razor in projects that use it, or when asked to use EastGuard. Run local EastGuard scans, explain EG diagnostics and canonical rule IDs, and review gaps in automated coverage.
---

# EastGuard

## Apply the standard

Identify the requested change or review scope. Read the target project's instructions, configuration,
nearby code and tests. Inspect the relevant diff, including staged changes. Preserve unrelated edits.
For review requests, report findings without changing the source.

Use the bundled [specification](references/SPECIFICATION.md) offline. Read the scope and conformance
section, then search for the relevant `### ID` headings or use the chapter index. Chapters 1–17
cover implementation and data, 18–23 architecture and UI, 24–30 verification, 31–34 code organization
and 35–37 collaboration. Chapter 38 is informative.

- Respect explicit project requirements (ARB-01). Identify local exceptions by rule ID, reason and impact.
  Keep MUST, SHOULD and MAY distinct. Apply framework rules only where that framework is used.
- Trace a real use case from input through decisions and writes to the observable result. Keep simple
  conditions near their use. Share one definition of a business decision. Allow independent decisions
  to evolve separately (KF-01–06).
- Check exceptions before rewriting. For MET-04, name the result of `await LoadAsync(id)` before passing
  it to `Send`. A technical factory such as `TimeSpan.FromMinutes(5)` can qualify for an exception
  after checking its overload and arguments. Preserve evaluation order and conditional execution.
- For changes, verify the affected behavior with the project's tests, including relevant failure cases.
  Recheck the diff and rerun any applicable scans after edits. Keep the project's own Git workflow.
- For ambiguous clauses, consult the [governing Swedish edition](https://github.com/East-Garden/ReadableCodeStandard/blob/e116562fb12c8200048db0e34089590147654122/sv/Standard.md).
  If unavailable, flag consequential uncertainty.

## Use EastGuard when relevant

Use a trusted existing CLI (`eastguard --version --json`) or the project's configured tool.
If missing and setup is authorized, run `python -I "<skill directory>/scripts/install_cli.py"`
with Python 3 and the .NET 10 SDK. Resolve the path from this SKILL.md. The helper uses the bundled
package or downloads the pinned version from GitHub if absent. It verifies SHA-256 before installing
under `~/.eastguard/tools` and reuses that version on later calls. Substitute the printed executable
path for `eastguard` below. If unavailable, continue manually and say which checks could not run.

Choose the smallest useful input. Replace example paths with the actual target.

- For untrusted or read-only input use `eastguard analyze Example.cs --no-save --json` or a single
  `.razor` file. C# has syntax checks without project binding. Razor covers limited markup.
  `--no-save` gives a summary without history. It cannot supply a run for `show`.
- Only restore or load trusted `.csproj`, `.sln` or `.slnx` inputs. MSBuild and generators can execute
  code and write files even with `--no-save`. Use a separate restored copy for a read-only workspace.
- For finding locations when local history is appropriate, run the following from the same directory.
  Replace RUN_ID with the returned `id`. Keep history private. Use a private `--store` directory on
  both commands when isolation is needed.

```sh
eastguard analyze App.slnx --json
eastguard show --run RUN_ID --limit 20 --offset 0 --json
eastguard explain EG0004 --json
```

Check exit status, `complete`, `issues`, target and coverage first. Exit 0 can include findings.
Exit 2 indicates incomplete input or command error, and 130 means cancellation. Report blockers
and avoid conclusions from partial counts. Rerun stale or unverifiable scans.
Filter `show` by `--file`, `--rule` or `--kind` as needed. Page to `matched` for exhaustive review.
Verify physical locations against the current diff before attributing findings to a change.

## Review and report

Use the [review checklist](references/Review.md) for risks automation misses. Start with its quick
review, then select relevant sections. Use `eastguard checklist --json` for manual and pending items.
A violation identifies a checked pattern. A review needs judgment. Check the actual code and clause
before drawing conclusions. A clean scan or alignment score cannot establish conformance.

Lead with consequential findings. Include location, scenario, impact, canonical rule ID, diagnostic
ID if present, recommended change and how to verify it. Distinguish confirmed defects from suggestions
and open decisions. Summarize scope, version, tests, coverage gaps and local exceptions proportionately.

## Sources

[EastGuard by East Garden and contributors](https://github.com/East-Garden/EastGuard) · [Community License](LICENSE).
The bundled specification and checklist come from the [EastGarden Readable Code Standard 1.0](https://github.com/East-Garden/ReadableCodeStandard/tree/e116562fb12c8200048db0e34089590147654122)
by East Garden and contributors. Only links were adjusted for standalone use. Both references retain
[CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/).
