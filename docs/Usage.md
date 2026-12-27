# EastGuard CLI guide

Start with the [one-command global install](../README.md#install-the-cli-globally) or
[install the agent skill](../README.md#install-the-agent-skill) for use across repositories.

## Installation options

The global install provides `eastguard` for your account. Verify it with `eastguard --version`.
If the command is missing, check `dotnet tool list --global` and add the
[.NET tools directory](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-tool-install#installation-locations)
to PATH if needed. The default is `%USERPROFILE%\.dotnet\tools` on Windows or
`$HOME/.dotnet/tools` on macOS and Linux. To remove the global tool, run
`dotnet tool uninstall --global EastGuard.Cli`.

For manual installation, choose an asset from [GitHub Releases](https://github.com/East-Garden/EastGuard/releases/latest).

- **Windows x64 executable.** Download `EastGuard.Cli.<version>.win-x64.exe` and run it directly
  with the .NET 10 x64 runtime. Use the .NET 10 SDK for project or solution analysis.
  You can rename the file to `eastguard.exe` and put it in a trusted directory on PATH.
- **.NET tool package.** Put `EastGuard.Cli.<version>.nupkg` alone in `./packages`. With the .NET
  10 SDK, run `dotnet tool install --global EastGuard.Cli --source ./packages`. For an isolated
  installation, replace `--global` with `--tool-path ./tools` and invoke `./tools/eastguard`
  (`./tools/eastguard.exe` on Windows). To update a tool that predates `eastguard update`,
  substitute `tool update` for `tool install` and use the original installation location.

## Update the CLI

Run `eastguard version` or `eastguard --version` to see the running version offline.
`eastguard update --check` asks GitHub for the latest stable EastGuard release without downloading it.
`eastguard update` checks again and installs only a newer version. Both commands support `--json`.
The updater verifies the SHA-256 digest from GitHub before installation. It leaves analyzer
references, settings and scan history alone.

| How you run EastGuard | What happens when you run `update` |
| --- | --- |
| .NET global or `--tool-path` installation | The .NET SDK updates the installation that launched the command. On Windows, Windows PowerShell starts the SDK after EastGuard exits to release file locks. Wait a few seconds, then check `eastguard version`. The command prints the SDK log path. |
| Windows x64 release executable | The new file keeps the same name and location. Rename the initial download to `eastguard.exe` for a stable command. A locked previous image can remain next to it as `*.exe.<id>.old`. You can remove that backup after all instances exit. |
| Source checkout or local tool manifest | Use `update --check` for information. Update your checkout or manifest separately. |

For automation, `version --json` returns `version` and `canUpdate`. Update JSON reports the
pre-install `currentVersion`, `latestVersion`, `updateAvailable`, `canUpdate`, `updated` and
`pendingLog`. A non-null `pendingLog` means Windows has scheduled the update. Exit 0 in that
case confirms the handoff only. Check the log for completion or failure. Explicit check and
installation errors exit 2. A successful check exits 0 even when a newer release exists.

The startup banner shows the same version as `eastguard version`. During interactive use, installed
copies also display a newer stable version in the banner when available. Run `eastguard update` to install it.
GitHub receives a request for release metadata without any source, paths or findings.
EastGuard caches the latest version and last attempt in `EastGuard/last-update-check` under local application data.
It waits 24 hours between attempts, including after a network failure. Automatic checks use a
two-second timeout and leave the original exit code unchanged. CI, redirected streams, `--quiet`,
`--no-banner`, `--json`, version and update commands skip this check. Set `EASTGUARD_NO_UPDATE_CHECK=1` for
offline use. Explicit update commands still contact GitHub.

## Choose an input

Run `eastguard analyze` from a trusted folder to select its single `.sln` or `.slnx` file.
If there is no solution, EastGuard looks for a single `.csproj` in the same folder.
It skips subfolders. If there are multiple candidates at the selected level or no matches,
the command exits with code 2. Pass an explicit path to skip discovery.

| Input | What EastGuard checks |
| --- | --- |
| `.cs` | Syntax with Roslyn's default parse settings and applicable `.editorconfig` preferences. |
| `.razor` | Seven limited markup checks on simple opening tags before the first inline code section. |
| `.csproj`, `.sln`, `.slnx` | Restored C# projects and their references, including semantic and project checks. Razor files supplied as additional documents are included in the document count. |

```sh
eastguard analyze ./Example.cs --no-save
eastguard analyze ./OrderForm.razor --no-save
eastguard analyze ./App.csproj
eastguard analyze ./App.slnx --json
```

Standalone C# analysis has no project symbols, type binding, symbol names, or migration pairing.
Semantic checks (LINQ-05, MET-03, VAR-01 and ASYNC-01), STR-10, and project checks require a workspace.
Conditional compilation can select different branches under the default parse settings. The Razor
scanner's scope excludes complex expressions, component semantics, and the rendered DOM.
See [check boundaries](Architecture.md#boundaries).

**Only load trusted projects.** Restore the target separately with its own SDK and package sources.
Design-time MSBuild can write intermediate files under `obj`. Build logic, generators, and
diagnostic suppressors can execute project code. To preserve a reference checkout, analyze a
separate restored copy or run a standalone file with `--no-save`.

## Experimental method naming

These opt-in checks use project symbols to ask one review question per ordinary method and
target framework. They run locally with the existing C# analysis. They require no additional
installation. Each review points to the method name and includes the supporting source locations.

| Rule | Diagnostic | Example that prompts review |
|---|---|---|
| EXP-NAM-001 | EG0901 | `int Increment(int x) => x - 1;` subtracts one. |
| EXP-NAM-002 | EG0902 | `int CurrentPage() => ++_page;` advances the page. |
| EXP-NAM-003 | EG0903 | `int Execute(Route route) => route.Stops.Length;` counts stops when Stops is an array. |

```sh
eastguard analyze App.slnx --experimental-naming
eastguard show --rule EXP-NAM-001 --json
eastguard show --rule EG0902
eastguard explain EXP-NAM-003
eastguard analyze App.slnx --no-experimental-naming
```

### Choose the setting

The CLI applies the first available setting to the whole project or solution run.

1. Pass `--experimental-naming` or `--no-experimental-naming` to `analyze`.
2. Set `EASTGUARD_EXPERIMENTAL_NAMING` to `true` or `1` to enable, or `false` or `0` to disable.
   For example, use `$env:EASTGUARD_EXPERIMENTAL_NAMING = 'true'` in PowerShell.
3. Use a target-specific file such as `App.slnx.egconfig` or `App.csproj.egconfig`.
4. Otherwise, EastGuard looks for the nearest `.egconfig` starting in the target directory and
   continuing through parent directories. The first file wins. Without a setting the checks stay off.

Use the following JSON in either file. Set the Boolean to `false` for a local opt-out.

```json
{ "experimentalNaming": true }
```

The field is case-sensitive. An empty object leaves the checks off. An invalid selected setting,
unknown field or unreadable configuration makes CLI analysis incomplete with exit 2. A higher-priority
override bypasses lower-priority values. Keep project roles in the separate `.egsettings.json` profile.
Standalone C# and Razor files have no bound method bodies. An explicit enable flag on a standalone
file adds an explanatory note and leaves the normal checks running.

The analyzer package resolves settings for each project. MSBuild supplies the environment variable
as a compiler-visible property and includes the project's `.csproj.egconfig` or nearest `.egconfig`
as an additional file. Use a shared `.egconfig` above the projects for both hosts. A solution-specific
file applies only to the CLI invocation on that solution. Restart the IDE after changing its environment
and reload the project after adding a file. Invalid or ambiguous analyzer configuration leaves naming
off. With naming enabled, the three diagnostics default to suggestions. Normal severity settings apply.

### Inspect the results

`rules --all` lists the experimental checks separately from standard coverage. JSON uses
`experimental` in the catalog, `experimentalNaming` and `checkedExperimentalRules` in the run,
and `evidence` in individual naming findings. Each evidence location uses one-based line and
column numbers and a UTF-16 length in the same source file. Review counts include the new questions.
`checkedRules` and `totalRules` still refer to the standard. Saved results retain their original
setting. Run `analyze` again to apply a changed flag, environment or file.

Treat a review as a prompt to inspect the code. A conditional assignment may never run, and a
generic verb can be meaningful in a particular domain. See the [matching limits](Architecture.md#method-naming).

## Analysis progress

In an interactive terminal, `analyze` shows a spinner and the current phase on standard error.
For a workspace, the spinner shows which project is compiling and how many documents the scanner
has reached in that project. Each target variant counts separately. The line clears before the
report appears. Very short runs may finish before the first frame.

Use `eastguard analyze ./App.slnx --no-progress` to hide the spinner without changing the report format.
EastGuard also skips progress for `--json`, redirected output or error streams, CI and `TERM=dumb`.

## Inspect findings and rules

```sh
eastguard show --run latest --kind review --limit 10
eastguard show --project Core --file Service.cs --symbol Read --offset 0 --limit 5 --json
eastguard show --rule EG0002
eastguard explain CS-08
eastguard checklist
eastguard checklist --rule TEST-01 --json
eastguard rules --all --json
```

File, project, and symbol filters use case-insensitive substring matching. Rule and diagnostic
filters use exact IDs. The default page size is 20. Offsets start at zero. Lines and columns
start at one and use physical UTF-16 positions. Each project and target variant is counted
separately. Different diagnostics can refer to the same location.

`explain` accepts a rule or diagnostic ID and describes its rationale and scope. `rules` lists
active checks. Use `rules --all` for the whole catalog. `checklist` emits a Markdown task list
or structured items with `--json`. A manual item requires human judgment. A pending item describes
an unresolved configuration or rule ownership decision. Automated coverage counts only checks
that ran.

## MET-04 argument calls

Name the result before passing it on. For example, split `Send(await LoadAsync(id))` into
`var order = await LoadAsync(id);` and `Send(order);`. A property such as `order.Id` can go directly
into the call. Receiver chains alone stay with the fluent and LINQ checks.

EastGuard reports each argument call at its own method name. A call with two nested arguments can
therefore have two findings. Parentheses, casts, null suppression, conditional access and `await`
around a direct result are recognized. Method calls, explicit and target-typed creation and constructor
initializers are eligible consumers. The `nameof` operator is outside the check.

| First applicable outcome | Diagnostic |
|---|---|
| Incomplete syntax, missing binding or standalone file without a semantic model | EG0120 review |
| Verified declarative matcher below | None |
| Project method, awaited result, async method, framework Task or ValueTask result, or a call that itself takes another direct call | EG0341 violation |
| Verified simple contract below | None |
| Unknown external call, unsupported overload or uncertain simplicity | EG0120 review |

Each level is independent. In `Consume(Math.Abs(Read()))` the call to `Abs` hides another
argument call, and a project method `Read` also violates the rule. An approved leaf stays approved.
The CLI scores MET-04 only on bound input. The analyzer defaults to a suggestion for EG0120 and
a warning for EG0341. Projects promoting warnings to errors should review EG0341 before adoption.

### Built-in contracts

- **Time values.** One-parameter `TimeSpan.FromDays` and `FromHours` accept Int32 or Double.
  `FromMinutes`, `FromSeconds`, `FromMilliseconds` and `FromMicroseconds` accept Int64 or Double.
  `FromTicks` takes Int64. Also supported are `DateOnly.FromDateTime(DateTime)`,
  `TimeOnly.FromDateTime(DateTime)` and the Int64 overloads of `DateTimeOffset.FromUnixTimeSeconds`
  and `FromUnixTimeMilliseconds`.
- **Conversions.** Parameterless `ToString()` declared by Boolean, Char, signed and unsigned 8-, 16-,
  32- and 64-bit integers, Single, Double, Decimal or Guid. Parsing, formatting overloads, custom
  mapping and general `Convert` calls have no exemption.
- **Test observations.** xUnit `Assert.Single(IEnumerable)`, `Single<T>(IEnumerable<T>)`,
  `IsType<T>(object)`, `IsAssignableFrom<T>(object)` and FakeItEasy `Fake.GetCalls(object)` qualify
  directly in selected xUnit assertions. Outer signatures are two-argument `Equal` (strings, generic
  values or generic enumerables), `Same` and `NotSame` on objects, single-argument `Empty` and
  `NotEmpty` on IEnumerable, `True` and `False` on Boolean, `Null` and `NotNull` on object, and the
  two synchronous `Single` signatures above. The method under test must run separately.
- **Declarative calls.** FakeItEasy `A<T>.That.Matches(Expression<Func<T, bool>>)` must be a direct
  argument of the call forming the expression body of a lambda passed to the Action or Func expression
  overload of `A.CallTo`. Nested calls inside the predicate are still checked. An arbitrary expression
  tree, lambda, test method or external assembly never grants blanket approval.

For the first three groups, EastGuard checks the bound operation for simple reads, literals,
built-in conversions, unary minus, `DateTime.Today` and nonvirtual auto-properties declared in the current
assembly. Getters from other projects stay unverified in both hosts. Additional calls, awaits, branches, writes, custom operators and uncertain getters
prevent automatic approval. The check cannot prove the behavior of deferred enumeration, evaluate
domain intent or judge a local name. Calls buried in arbitrary arithmetic, interpolation or branching
expressions are outside direct argument matching. Custom awaitables without an explicit await may
need review. The same applies to unrecognized library versions and overloads.

Use `eastguard explain MET-04` for the group and `eastguard show --rule EG0341` for violations.
Standalone checks cannot verify exceptions. Rerun against the restored solution before acting.

## EastGuard readability score and interactive reports

```sh
eastguard analyze ./App.slnx --file-scores --report ./artifacts/scan.html
eastguard show --file OrderService.cs
eastguard show --run latest --report ./artifacts/saved.html
eastguard analyze ./Example.cs --no-save --json --report ./artifacts/example.html
```

The **EastGuard readability score** is the percentage of scored checks without violations.
A check is one standard rule capable of reporting violations on one analyzed file path. For example,
if 10 such rules ran and two produced violations, that file scores 80%. Repeated violations of
either rule still count as two failed checks in total. A linked or multi-targeted file gets one
check per distinct rule across its variants. A violation in any variant fails that check.

The application percentage uses the combined counts across files. ARK-02 adds one check per
tested presentation project variant, regardless of how many routes it reports. Percentages round
to two decimal places. Only a run with zero failed checks can reach 100%.

- Reviews, including local style conflicts, carry no penalty. Review-only rules, experimental naming,
  unchecked rules, generated files and excluded migrations contribute no checks.
- Incomplete scans, runs from another engine and inputs with no scorable checks (such as standalone
  Razor markup) show `N/A` or JSON `null`. A stale score describes the saved inputs.
- A high score can coexist with many review items and limited coverage. Compare like scopes and
  check the coverage before drawing conclusions about adherence to the full standard.

Use `--file-scores` with `analyze` or `show` for text output ordered by lowest score first.
`show --file` also displays scores for matching paths. For compatibility, JSON keeps the readability
score in `alignment.score`, with `alignment.checks`, `alignment.failed` and `alignment.files`.
Each file includes its path, score, check and failure counts, and raw violation and review totals.
Filters and paging leave the application score and file scores unchanged.

### Explore the HTML report

By default, `analyze` writes `eastguard-report.html` in the [run store](#manage-local-history)
and prints its location. Each default export replaces the previous HTML file in that store.
Use `--report` to keep a separate copy. With `--no-save` the HTML file is still written.
Use `--no-save --text` to skip both history and HTML.

In an interactive terminal, `analyze` opens the finished report in your default browser.
Use `--no-open` to export without launching a browser. CI, redirected streams, `TERM=dumb`,
`--quiet`, `--json` and `show` also skip the browser. If the browser fails to start,
open the printed path manually. The analysis exit code stays the same.

`--text` selects plain terminal output. `--json`, `--file-scores` and `--analyzer-graph` also
skip the default export, and can be combined with an explicit `--report`.

`--report <path.html>` writes the whole scan, including all findings, even when `show` filters or
pages the terminal results. EastGuard creates parent directories and replaces an existing report.
Use a dedicated output path. The export works with `--no-save` and leaves `--json` output parseable.
Incomplete scans still produce a report with issues and exit 2.

Open the HTML file locally in a browser with JavaScript enabled. Sort files, select a path to
inspect its findings, or search for a symbol, project or diagnostic. Expand a finding to read
guidance, conflicts and evidence locations when available. Coverage lists checked and unchecked
rules. Details includes the run ID, input freshness at export, project variants, notes and timings.

Keep reports private. The self-contained file embeds paths, symbol names, findings and technical
messages. It requires no network access and omits source text and cache data.

## Interpret results

| Field or status | Meaning |
| --- | --- |
| `violation` | A confirmed pattern within the documented scope of the check. |
| `review` | A finding that needs judgment, such as a long line or conflicting local style. |
| `notes` | Context that affects interpretation. |
| `coverage` | Checked documents or project variants per rule. Zero means the rule did not run. |
| `ruleChecked` | Whether the requested rule ran in the saved analysis. Null when no rule was requested or the engine changed. |
| `complete=false` | The analysis was incomplete. Check `issues` before using its counts. |

Check `complete`, `target`, `scope`, and `freshness` together. See
[paired migration exclusions](Architecture.md#loading-and-diagnostics) and
[rule-specific limits](Architecture.md#boundaries) for details.

### Use JSON in scripts and agents

`analyze --json` returns the summary, coverage, and phase timings. `show --json` includes a page
of `findings`. Its `violations` and `reviews` counts cover the whole run, and `matched` is the
filtered count before paging. Use `explain <id> --json` for guidance on a single rule or diagnostic.

Exit 0 means the command succeeded, including runs with findings. Exit 2 means incomplete input
or a command error. Check `issues` or standard error. Exit 130 means cancellation. A historical
query may succeed even when its saved inputs have changed.

## Compare runs

From PowerShell, capture the ID of each run.

```powershell
$before = eastguard analyze ./App.slnx --json | ConvertFrom-Json
# Make the intended code change, then analyze again.
$after = eastguard analyze ./App.slnx --json | ConvertFrom-Json
eastguard compare $before.id --run $after.id
```

`compare` reports count differences for complete runs with the same target, profile, naming setting and engine.
Equal counts can hide different findings. Use `show --run` on each run to inspect individual results.

## Manage local history

Runs are saved under local application data in `EastGuard/<working-directory hash>`.
Run your queries from the same directory or pass `--store <directory>` to `analyze`, `show`,
and `compare`. `latest` refers to the last saved attempt, including a failed analysis.

Use `--full` to recompute all observations, including after a corrupt run. Use `--no-save` to
skip all history access during analysis. Keep history directories private and use trusted stores.
Runs include paths, symbol names, hashes, and technical error messages, and remain until removed.

| Freshness | Meaning |
| --- | --- |
| `new` | Newly computed result. |
| `unchanged` | Standalone file inputs still match. |
| `knownInputsOnly` | Known files and project inventories match. External conditions may have changed. |
| `stale` or `engineChanged` | Run the analysis again. |
| `unreadable` | Some inputs could not be verified. |

See [reuse and freshness](Architecture.md#reuse-and-freshness) for the scope of input verification.

## Check project dependencies with roles

ARK-02 finds direct and transitive paths from presentation projects to application implementations.
For a project or solution, EastGuard looks beside the input for `<target>.egsettings.json`, then
`<target>.egsettings`, then the older `<target>.eastguard.json` name. If no profile exists, an
interactive run offers to create `<target>.egsettings.json`. Answer `y` to generate the profile
from the loaded project graph and check ARK-02 in the same run. Press Enter to continue without
a profile. JSON and non-interactive runs reuse existing profiles and skip the prompt.

The generated profile maps each project file once, including project references. It infers roles
from project name suffixes. `Presentation`, `UI`, and `Views` map to `presentation`. `Application`
and `ApplicationServices` map to `application`. `Web` maps to `startup` when the graph has a separate
presentation project and to `presentation` otherwise. `Host`, `AppHost`, `Startup`, `Worker`, and
`MailHandler` map to `startup`. Other projects, including contracts and libraries, map to `other`.
Review the inferred roles and update the map as your project graph changes.

Use `--profile` to select an existing custom profile. Paths in the map are relative to the profile file.
Use `--analyzer-graph App.eastguard.graph.xml` to export the evaluated graph after a complete run
with a profile. The Roslyn analyzer reads the graph as an additional file for EG0011.
See the [analyzer setup](../README.md#ide-and-build-warnings).

```json
{
  "projects": {
    "src/Views/Views.csproj": "presentation",
    "src/Services/Services.csproj": "application",
    "src/Contracts/Contracts.csproj": "other",
    "src/Host/Host.csproj": "startup"
  }
}
```

```sh
eastguard analyze ./App.slnx --profile ./roles.json
eastguard show --rule ARK-02
```

Coverage stays at zero for ARK-02 without a profile or when the graph has no presentation or
application role. An incomplete map fails the run. Findings point to the start of the project file
and show one shortest path for each reachable destination.
