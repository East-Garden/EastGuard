using EastGuard.Cli.Catalog;
using EastGuard.Cli.Runs;

namespace EastGuard.Cli;

internal sealed record Readability(decimal? Score, int Checks, int Failed, FileReadability[] Files)
{
    public static Readability Calculate(AnalysisRun run)
    {
        var canScore = run.Complete && run.Engine == AnalysisRun.GetEngine();
        var eligible = RuleCatalog.Current.Active
            .Where(group => group.CanReportViolation && (run.Scope != "syntax" || group.Scope != "semantic"))
            .SelectMany(group => group.Ids)
            .ToHashSet(StringComparer.Ordinal);
        var findings = run.Findings.ToLookup(finding => finding.File, StringComparer.Ordinal);
        var files = new List<FileReadability>();

        // A linked or multi-targeted file gets one opportunity per rule across all its variants.
        var paths = run.Files
            .Where(file => file.Rules.Length > 0)
            .GroupBy(file => file.Path);

        foreach (var group in paths)
        {
            var rules = group.SelectMany(file => file.Rules)
                .Where(eligible.Contains)
                .ToHashSet();
            var items = findings[group.Key];
            var violations = items.Where(item => item.Kind == "violation")
                .ToArray();
            var reviews = items.Count(item => item.Kind == "review");
            var failed = violations.Select(item => item.Rule)
                .Intersect(rules)
                .Count();
            var score = Percentage(rules.Count, failed, canScore);
            files.Add(new FileReadability(group.Key, score, rules.Count, failed, violations.Length, reviews));
        }

        // ARK-02 is checked once per presentation variant, even if it reports several routes.
        var failedProjects = run.Findings
            .Where(item => item.Rule == "ARK-02" && item.Kind == "violation")
            .DistinctBy(item => (item.ProjectPath, item.Project, item.Framework))
            .Count();
        var checks = files.Sum(file => file.Checks) + run.PresentationVariants;
        var failures = files.Sum(file => file.Failed) + failedProjects;
        var ordered = files.OrderBy(file => file.Score ?? decimal.MaxValue)
            .ThenBy(file => file.Path, StringComparer.Ordinal)
            .ToArray();

        var overallScore = Percentage(checks, failures, canScore);

        return new Readability(overallScore, checks, failures, ordered);
    }

    private static decimal? Percentage(int checks, int failed, bool canScore)
    {
        if (!canScore || checks == 0)
        {
            return null;
        }

        var percentage = decimal.Round(100m * (checks - failed) / checks, 2, MidpointRounding.AwayFromZero);

        // Reserve 100% for scans without any failures, including very large solutions.
        return failed > 0 ? Math.Min(99.99m, percentage) : percentage;
    }
}

internal sealed record FileReadability(string Path, decimal? Score, int Checks, int Failed, int Violations, int Reviews);
