# EastGuard CLI guide

Start with the [installation instructions](../README.md#get-started). The commands here assume
`eastguard` is on your PATH. For a tool-path install, use the path to the executable instead.

## Choose an input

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

## Analysis progress

In an interactive terminal, `analyze` shows a spinner and the current phase on standard error.
For a workspace, the spinner shows which project is compiling and how many documents the scanner
has reached in that project. Each target variant counts separately. The line clears before the
report appears. Very short runs may finish before the first frame.

Use `eastguard analyze ./App.slnx --no-progress` to hide the spinner and keep the text report.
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

`compare` reports count differences for complete runs with the same target, profile, and engine.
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
