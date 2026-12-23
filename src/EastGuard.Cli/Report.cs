using System.Text.Json;
using EastGuard.Cli.Catalog;
using EastGuard.Cli.Runs;

namespace EastGuard.Cli;

internal static class Report
{
    public static void Write(SavedRun saved, Options options, TextWriter output)
    {
        var run = saved.Run;
        var historical = options.Command == "show";
        var freshness = historical ? InputHash.GetStatus(run) : "new";
        var count = run.Files.Count(f => f.Rules.Length > 0);
        var generated = run.Files.Count(f => f.Generated);
        var excludedMigrations = run.Files.Count(f => f.ExcludedMigration);
        var readability = Readability.Calculate(run);
        var coverage = GetCoverage(run);
        var checkedRules = coverage.Count(c => c.Checked && run.AvailableRules.Contains(c.Rule));
        var checkedExperimentalRules = coverage.Count(c => c.Checked) - checkedRules;
        var violations = run.Findings.Count(f => f.Kind == "violation");
        var reviews = run.Findings.Count(f => f.Kind == "review");
        bool? ruleChecked = null;

        if (options.Rule != null && freshness != "engineChanged")
        {
            var group = RuleCatalog.Current.GetRule(options.Rule);
            ruleChecked = coverage.Any(c => group.Ids.Contains(c.Rule) && c.Checked);
        }

        var matches = run.Findings
            .Where(options.Matches)
            .ToList();
        var page = matches
            .OrderBy(f => f.File, StringComparer.Ordinal)
            .ThenBy(f => f.Line)
            .ThenBy(f => f.Column)
            .Skip(options.Page.Offset)
            .Take(options.Page.Limit)
            .ToArray();

        if (options.Json || options.ReportPath != null)
        {
            var result = new
            {
                saved.Id,
                run.Schema,
                run.Version,
                run.Standard,
                run.Target,
                run.Scope,
                run.Profile,
                run.Started,
                run.Complete,
                freshness,
                run.Milliseconds,
                run.Timings,
                run.CacheHits,
                projects = run.Projects,
                documents = count,
                generated,
                excludedMigrations,
                checkedRules,
                run.ExperimentalNaming,
                checkedExperimentalRules,
                ruleChecked,
                totalRules = RuleCatalog.Current.Groups.Sum(g => g.Ids.Length),
                coverage,
                alignment = readability, // Preserve the published JSON contract.
                violations,
                reviews,
                run.Issues,
                run.Notes,
                matched = matches.Count,
                findings = historical ? page : []
            };

            if (options.ReportPath != null)
            {
                var full = result with
                {
                    findings = run.Findings.ToArray(),
                    matched = run.Findings.Count,
                    ruleChecked = null
                };
                HtmlReport.Write(options.ReportPath, full, run, freshness);
            }

            if (options.Json)
            {
                output.WriteLine(JsonSerializer.Serialize(result, JsonSerializerOptions.Web));

                return;
            }

            output.WriteLine($"Interactive report written to {options.ReportPath}.");
        }

        var status = run.Complete ? "Complete" : "INCOMPLETE";
        output.WriteLine($"{status} · {saved.Id} · {run.Scope} · {run.Milliseconds} ms");
        output.WriteLine(run.Target);

        if (historical)
        {
            output.WriteLine(freshness switch
            {
                "stale" => "STALE – known inputs have changed.",
                "engineChanged" => "STALE – the analysis engine has changed.",
                "unreadable" => "UNKNOWN – some inputs could not be read.",
                "unchanged" => "Saved run – file and known configuration unchanged.",
                _ => "Saved run – known inputs match. The project graph may have changed."
            });
        }

        foreach (var error in run.Issues.Take(5))
        {
            output.WriteLine($"! {error}");
        }

        if (run.Issues.Count > 5)
        {
            output.WriteLine($"Use --json to see {run.Issues.Count - 5} more issues.");
        }

        foreach (var note in run.Notes)
        {
            output.WriteLine(note);
        }

        output.WriteLine($"Project variants {run.Projects.Count} · Documents {count} · Generated {generated}");

        if (excludedMigrations > 0)
        {
            output.WriteLine($"Paired migrations excluded from style checks {excludedMigrations}");
        }

        output.WriteLine($"Rules checked {checkedRules} · Documents with reused syntax {run.CacheHits}");

        if (run.ExperimentalNaming)
        {
            output.WriteLine($"Experimental naming checks {checkedExperimentalRules}");
        }

        output.WriteLine($"Violations {violations} · Review items {reviews}");

        var basis = readability.Score == null
            ? "no comparable checks"
            : $"{readability.Checks - readability.Failed} of {readability.Checks} checks without violations";
        output.WriteLine($"EastGuard readability score {FormatScore(readability.Score)} · {basis}");

        if (options.FileScores || options.File != null)
        {
            foreach (var file in readability.Files)
            {
                if (options.File == null || file.Path.Contains(options.File, StringComparison.OrdinalIgnoreCase))
                {
                    var path = Path.GetRelativePath(Environment.CurrentDirectory, file.Path);
                    output.WriteLine($"  {FormatScore(file.Score),8}  {path}");
                }
            }
        }

        if (!historical)
        {
            output.WriteLine("Rule              Documents   Projects   Violations   Reviews");

            foreach (var row in coverage)
            {
                if (!row.Checked)
                {
                    output.WriteLine($"{row.Rule,-17} not checked");

                    continue;
                }

                var totals = $"{row.Documents,9} {row.Projects,10} {row.Violations,12} {row.Reviews,9}";
                output.WriteLine($"{row.Rule,-17} {totals}");
            }

            return;
        }

        if (ruleChecked == false)
        {
            output.WriteLine($"The run did not check {options.Rule}.");
        }

        output.WriteLine($"Showing {page.Length} of {matches.Count} matching findings.");

        foreach (var finding in page)
        {
            var file = Path.GetRelativePath(Environment.CurrentDirectory, finding.File);
            output.WriteLine($"{file}({finding.Line},{finding.Column}) {finding.Project} {finding.Symbol}");
            output.WriteLine($"  {finding.Rule} {finding.Id} {finding.Kind}  {finding.Message} {finding.Conflict}");

            if (finding.Evidence is { Length: > 0 } evidence)
            {
                var positions = evidence.Select(e => $"({e.Line},{e.Column})");
                output.WriteLine($"  Evidence at {string.Join(", ", positions)}");
            }
        }
    }

    public static void Compare(SavedRun before, SavedRun after, bool json, TextWriter output)
    {
        if (!before.Run.Complete || !after.Run.Complete ||
            before.Run.Engine != after.Run.Engine || before.Run.Target != after.Run.Target ||
            before.Run.ExperimentalNaming != after.Run.ExperimentalNaming ||
            before.Run.Profile != after.Run.Profile || before.Run.Profile != null &&
            before.Run.Inputs[before.Run.Profile] != after.Run.Inputs[before.Run.Profile])
        {
            throw new InvalidDataException("Compare complete runs with the same target, profile, naming setting and engine.");
        }

        var oldRows = GetCoverage(before.Run);
        var newRows = GetCoverage(after.Run);
        var compared = oldRows
            .Select(c => c.Rule)
            .Union(newRows.Select(c => c.Rule))
            .Order(StringComparer.Ordinal);
        var changes = compared
            .Select(rule => Difference(rule, oldRows, newRows))
            .ToArray();

        if (json)
        {
            output.WriteLine(JsonSerializer.Serialize(
                new { from = before.Id, to = after.Id, changes },
                JsonSerializerOptions.Web));

            return;
        }

        output.WriteLine($"Changes in counts from {before.Id} to {after.Id}");

        foreach (var row in changes)
        {
            var counts = $"violations {row.Violations}  reviews {row.Reviews}";
            output.WriteLine($"{row.Rule}  documents {row.Documents}  projects {row.Projects}  {counts}");
        }
    }

    private static string FormatScore(decimal? score)
    {
        return score == null ? "N/A" : $"{score:0.##}%";
    }

    private static Coverage Difference(string rule, Coverage[] oldRows, Coverage[] newRows)
    {
        var empty = new Coverage(rule, 0, 0, 0, 0);
        var before = oldRows.SingleOrDefault(c => c.Rule == rule) ?? empty;
        var after = newRows.SingleOrDefault(c => c.Rule == rule) ?? empty;

        return new Coverage(
            after.Rule,
            after.Documents - before.Documents,
            after.Projects - before.Projects,
            after.Violations - before.Violations,
            after.Reviews - before.Reviews);
    }

    private static Coverage[] GetCoverage(AnalysisRun run)
    {
        var result = new List<Coverage>();

        var extra = run.ExperimentalNaming ? RuleCatalog.Current.Experimental.SelectMany(g => g.Ids) : [];

        foreach (var rule in run.AvailableRules.Concat(extra))
        {
            var count = run.Files.Count(f => f.Rules.Contains(rule));
            var violations = run.Findings.Count(f => f.Rule == rule && f.Kind == "violation");
            var reviews = run.Findings.Count(f => f.Rule == rule && f.Kind == "review");
            var projects = rule switch
            {
                "ARK-02" => run.PresentationVariants,
                "ARK-01" or "NULL-04" => run.ReviewedProjects,
                _ => 0
            };
            result.Add(new Coverage(rule, count, projects, violations, reviews));
        }

        return result.ToArray();
    }

    private sealed record Coverage(string Rule, int Documents, int Projects, int Violations, int Reviews)
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public bool Checked => Documents > 0 || Projects > 0;
    }
}
