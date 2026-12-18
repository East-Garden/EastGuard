using EastGuard.Analysis.Rules;
using EastGuard.Cli.Banner;
using EastGuard.Cli.Catalog;
using EastGuard.Cli.Runs;

namespace EastGuard.Cli;

internal sealed record Options(string Command, string Argument)
{
    public string Store { get; init; } = RunStore.DefaultDirectory();
    public string Run { get; init; } = "latest";
    public string? Rule { get; init; }
    public string? Profile { get; init; }
    public string? AnalyzerGraph { get; init; }
    public string? ReportPath { get; init; }
    public bool NoOpen { get; init; }
    public bool FileScores { get; init; }
    public string? File { get; init; }
    public string? Project { get; init; }
    public string? Symbol { get; init; }
    public string? Kind { get; init; }
    public Page Page { get; init; } = new(0, 20);
    public bool Json { get; init; }
    public bool Full { get; init; }
    public bool? ExperimentalNaming { get; init; }
    public bool NoSave { get; init; }
    public bool All { get; init; }
    public bool Quiet { get; init; }
    public bool CheckOnly { get; init; }
    public BannerOptions Banner { get; init; } = new();
    private bool NoProgress { get; init; }
    public bool ShowProgress => Command == "analyze" && !Json && !NoProgress;

    public static Options Parse(string[] args)
    {
        var command = args.FirstOrDefault() switch
        {
            null or "help" or "--help" or "-h" => "help",
            "--version" => "version",
            var name => name
        };
        string[] allowed = command switch
        {
            "analyze" =>
            [
                "--store", "--full", "--no-save", "--profile", "--no-progress", "--analyzer-graph",
                "--experimental-naming", "--no-experimental-naming", "--report", "--file-scores", "--text", "--no-open"
            ],
            "show" =>
            [
                "--store", "--run", "--rule", "--file", "--symbol", "--kind", "--project", "--offset", "--limit",
                "--report", "--file-scores"
            ],
            "compare" => ["--store", "--run"],
            "rules" => ["--all"],
            "checklist" => ["--rule"],
            "update" => ["--check"],
            "explain" or "help" or "version" => [],
            _ => throw new ArgumentException("Unknown command. See eastguard --help.")
        };

        string? argument = null;
        var values = new Dictionary<string, string>();

        for (var index = 1; index < args.Length; index++)
        {
            var key = args[index];

            if (!key.StartsWith("--") && argument == null && command is "analyze" or "compare" or "explain")
            {
                argument = key;

                continue;
            }

            var common = key is "--json" or "--quiet" or "--no-banner" or "--no-color"
                or "--banner-mode" or "--banner-aspect-ratio";

            if ((!common && !allowed.Contains(key)) || values.ContainsKey(key))
            {
                throw new ArgumentException($"Unexpected or duplicate argument {key}.");
            }

            if (key is "--json" or "--file-scores" or "--all" or "--full" or "--no-save" or "--quiet" or "--no-banner"
                or "--no-color" or "--no-progress" or "--experimental-naming" or "--no-experimental-naming"
                or "--check" or "--text" or "--no-open")
            {
                values.Add(key, "");

                continue;
            }

            index++;

            if (index >= args.Length || args[index].StartsWith("--") || string.IsNullOrWhiteSpace(args[index]))
            {
                throw new ArgumentException($"Missing value for {key}.");
            }

            values.Add(key, args[index]);
        }

        if (command == "analyze" && argument == null)
        {
            argument = AnalysisTarget.Discover(Environment.CurrentDirectory);
        }

        if (command is "analyze" or "compare" or "explain" && string.IsNullOrWhiteSpace(argument))
        {
            throw new ArgumentException($"Missing argument for {command}. See eastguard --help.");
        }

        if (!int.TryParse(values.GetValueOrDefault("--limit", "20"), out var limit) || limit < 1 ||
            !int.TryParse(values.GetValueOrDefault("--offset", "0"), out var offset) || offset < 0)
        {
            throw new ArgumentException("Use integers. Set --limit to at least 1 and --offset to at least 0.");
        }

        var naming = values.ContainsKey("--experimental-naming");
        var disableNaming = values.ContainsKey("--no-experimental-naming");

        if (naming && disableNaming)
        {
            throw new ArgumentException("Choose either --experimental-naming or --no-experimental-naming.");
        }

        var kind = values.GetValueOrDefault("--kind");

        if (kind is not (null or "violation" or "review"))
        {
            throw new ArgumentException("Choose violation or review.");
        }

        var rule = values.GetValueOrDefault("--rule")?.ToUpperInvariant();
        var analyzerGraph = values.GetValueOrDefault("--analyzer-graph");

        if (analyzerGraph != null && !analyzerGraph.EndsWith(ArchitectureGraphFile.Suffix, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException($"--analyzer-graph requires a path ending with {ArchitectureGraphFile.Suffix}.");
        }

        var reportPath = values.GetValueOrDefault("--report");

        if (reportPath != null && !reportPath.EndsWith(".html", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("--report requires a path ending with .html.");
        }

        if (rule != null)
        {
            RuleCatalog.Current.GetRule(rule);
        }

        var store = values.GetValueOrDefault("--store") ?? RunStore.DefaultDirectory();
        var json = values.ContainsKey("--json");
        var text = values.ContainsKey("--text");
        var fileScores = values.ContainsKey("--file-scores");

        if (text && (json || reportPath != null))
        {
            throw new ArgumentException("Use --text without --json or --report.");
        }

        if (command == "analyze" && reportPath == null && !json && !text && !fileScores && analyzerGraph == null)
        {
            var directory = Path.GetFullPath(store);
            reportPath = Path.Combine(directory, "eastguard-report.html");
        }

        return new Options(command, argument ?? "")
        {
            Store = store,
            Run = values.GetValueOrDefault("--run", "latest"),
            Rule = rule,
            Profile = values.GetValueOrDefault("--profile"),
            AnalyzerGraph = analyzerGraph,
            ReportPath = reportPath,
            NoOpen = values.ContainsKey("--no-open"),
            FileScores = fileScores,
            File = values.GetValueOrDefault("--file"),
            Project = values.GetValueOrDefault("--project"),
            Symbol = values.GetValueOrDefault("--symbol"),
            Kind = kind,
            Page = new Page(offset, limit),
            Json = json,
            Full = values.ContainsKey("--full"),
            ExperimentalNaming = naming || disableNaming ? naming : null,
            NoSave = values.ContainsKey("--no-save"),
            All = values.ContainsKey("--all"),
            Quiet = values.ContainsKey("--quiet"),
            CheckOnly = values.ContainsKey("--check"),
            NoProgress = values.ContainsKey("--no-progress"),
            Banner = BannerOptions.Parse(values)
        };
    }

    public bool Matches(Finding finding)
    {
        return (Rule == null || finding.Rule == Rule || finding.Id == Rule)
            && (File == null || finding.File.Contains(File, StringComparison.OrdinalIgnoreCase))
            && (Project == null || finding.Project.Contains(Project, StringComparison.OrdinalIgnoreCase))
            && (Symbol == null || finding.Symbol?.Contains(Symbol, StringComparison.OrdinalIgnoreCase) == true)
            && (Kind == null || finding.Kind == Kind);
    }
}

internal sealed record Page(int Offset, int Limit);
