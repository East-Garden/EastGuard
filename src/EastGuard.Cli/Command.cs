using System.Text.Json;
using EastGuard.Cli.Catalog;
using EastGuard.Cli.Runs;
using EastGuard.Cli.Scanning;
using EastGuard.Cli.Updates;

namespace EastGuard.Cli;

internal static class Command
{
    private const string Help = """
        EastGuard · EastGarden Readable Code Standard 1.0

        eastguard analyze [file.cs|file.razor|project.csproj|solution.sln[x]] [--profile roles.json] [--full] [--no-save]
                          [--report path.html] [--no-open] [--text | --json] [--file-scores]
                          [--experimental-naming | --no-experimental-naming]
        eastguard show [--run latest|id] [--rule ID] [--file text] [--project text]
                       [--symbol text] [--kind violation|review] [--limit N] [--offset N]
        eastguard compare <earlier-run-id> [--run latest|id]
        eastguard rules [--all]
        eastguard checklist [--rule ID]
        eastguard explain <rule-id|diagnostic-id>
        eastguard version | --version
        eastguard update [--check]

        Update checks GitHub Releases and installs the latest stable CLI. Use --check to preview only.
        Set EASTGUARD_NO_UPDATE_CHECK=1 to disable automatic notices in interactive sessions.

        All commands support --json. Runs are stored per working directory or in --store <folder>.
        Banner options: --no-banner, --quiet, --no-color, --banner-mode auto|full|compact|minimal,
                        --banner-aspect-ratio <cell height / width>
        Analyze looks for one .sln or .slnx in the current folder, then one .csproj if no solution exists.
        It reuses <target>.egsettings.json or <target>.egsettings.
        For project and solution naming reviews, the flag overrides EASTGUARD_EXPERIMENTAL_NAMING
        and then .egconfig ({"experimentalNaming": true}). Default off. See rules --all.
        Interactive analysis offers to create a profile for ARK-02 when one is missing.
        Use --analyzer-graph <name.eastguard.graph.xml> to export the evaluated graph for the IDE analyzer.
        Use --file-scores with analyze or show to see the EastGuard readability score for each file.
        Use --report <path.html> with analyze or show to export the entire scan as interactive HTML.
        Analyze defaults to eastguard-report.html in the run store and opens it in interactive sessions.
        Use --no-open to skip the browser. Use --text for terminal output only.
        --json, --file-scores and --analyzer-graph skip the default HTML export.
        Use --no-progress with analyze to hide the interactive spinner.
        Analyze trusted projects only. MSBuild and source generators can run project code.
        """;

    public static async Task<int> ExecuteAsync(
        string[] args,
        TextWriter output,
        ProfilePrompt? profilePrompt,
        CancellationToken cancellationToken)
    {
        var options = Options.Parse(args);

        return await ExecuteAsync(options, output, profilePrompt, cancellationToken);
    }

    public static async Task<int> ExecuteAsync(
        Options options,
        TextWriter output,
        ProfilePrompt? profilePrompt,
        CancellationToken cancellationToken)
    {
        if (options.Command is "update" or "version")
        {
            return await UpdateCommand.ExecuteAsync(options, output, cancellationToken);
        }

        if (options.Command == "help")
        {
            output.WriteLine(Help);

            return 0;
        }

        if (options.Command == "checklist")
        {
            WriteChecklist(options, output);

            return 0;
        }

        if (options.Command is "rules" or "explain")
        {
            WriteRules(options, output);

            return 0;
        }

        var store = new RunStore(options.Store);
        SavedRun saved;

        if (options.Command == "analyze")
        {
            var profile = await ProjectRoleProfile.SelectAsync(options, profilePrompt, cancellationToken);
            await using var progress = AnalysisProgress.Start(options);
            AnalysisRun? previous = null;

            if (!options.Full && !options.NoSave)
            {
                progress?.Report("Reading previous results...");
                previous = store.FindLatest()?.Run;
            }

            var run = await AnalysisRunner.AnalyzeAsync(options, previous, progress, profile, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            var id = "unsaved";

            if (!options.NoSave)
            {
                progress?.Report("Saving results...");
                id = store.Save(run);
            }

            saved = new SavedRun(id, run);
        }
        else
        {
            saved = store.Get(options.Run);
        }

        if (options.Command == "compare")
        {
            var before = store.Get(options.Argument);
            Report.Compare(before, saved, options.Json, output);
        }
        else
        {
            Report.Write(saved, options, output);
        }

        return saved.Run.Complete ? 0 : 2;
    }

    private static void WriteChecklist(Options options, TextWriter output)
    {
        var catalog = RuleCatalog.Current;
        var selected = options.Rule == null ? null : catalog.GetRule(options.Rule);
        var items = catalog.Groups
            .Where(g => g.Status is "manual" or "pending" && (selected == null || selected == g))
            .Select(g => new { g.Ids, g.Status, g.Title, g.Action })
            .ToArray();

        if (options.Json)
        {
            output.WriteLine(JsonSerializer.Serialize(items, JsonSerializerOptions.Web));

            return;
        }

        foreach (var item in items)
        {
            var ids = string.Join(", ", item.Ids);
            output.WriteLine($"- [ ] {ids} · {item.Status} · {item.Title}");
            output.WriteLine($"  {item.Action}");
        }
    }

    private static void WriteRules(Options options, TextWriter output)
    {
        var catalog = RuleCatalog.Current;

        if (options.Command == "explain")
        {
            var group = catalog.GetRule(options.Argument);

            if (options.Json)
            {
                output.WriteLine(JsonSerializer.Serialize(group, JsonSerializerOptions.Web));

                return;
            }

            var ids = string.Join(", ", group.Ids);
            output.WriteLine($"{ids} · {group.Title} · {group.Status} ({group.Classification})");
            output.WriteLine(group.Method);
            output.WriteLine($"Exceptions – {group.Exceptions}");
            output.WriteLine($"Scope – {group.Limitations}");

            foreach (var check in group.Checks)
            {
                output.WriteLine($"{check.Id}  {check.Message.TrimEnd('.')}. {check.Reason}");
            }

            if (group.Action != null)
            {
                output.WriteLine(group.Action);
            }

            var fix = group.CanFix ? "yes" : "no";
            output.WriteLine($"Tests {group.Tests} · IDE quick fix {fix}");

            return;
        }

        var groups = options.All ? catalog.Groups : catalog.Active.ToArray();
        var total = catalog.Groups.Sum(g => g.Ids.Length);

        if (options.Json)
        {
            var result = options.All ? catalog : catalog with { Groups = groups, Experimental = [] };
            output.WriteLine(JsonSerializer.Serialize(result, JsonSerializerOptions.Web));

            return;
        }

        var active = catalog.Active.Sum(g => g.Ids.Length);
        output.WriteLine($"Standard {catalog.Standard} · checks cover parts of {active} of {total} rule IDs");

        foreach (var group in options.All ? groups.Concat(catalog.Experimental) : groups)
        {
            var ids = string.Join(", ", group.Ids);
            output.WriteLine($"{ids,-16} {group.Classification} {group.Status,-14} {group.Title}");
        }
    }
}
