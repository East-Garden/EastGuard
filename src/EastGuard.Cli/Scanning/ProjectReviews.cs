using EastGuard.Analysis.Rules;
using EastGuard.Cli.Catalog;
using EastGuard.Cli.Runs;
using Microsoft.CodeAnalysis;

namespace EastGuard.Cli.Scanning;

internal static class ProjectReviews
{
    public static void Analyze(AnalysisRun run, Runs.ProjectInfo project, CompilationOptions options)
    {
        run.ReviewedProjects++;

        foreach (var id in ProjectChecks.Analyze(project.Path, options))
        {
            Add(run, project, id);
        }
    }

    private static void Add(AnalysisRun run, Runs.ProjectInfo project, string id)
    {
        var group = RuleCatalog.Current.GetRule(id);
        var check = group.Checks.Single(check => check.Id == id);
        run.Findings.Add(new Finding
        {
            Id = check.Id,
            Rule = group.Ids.Single(),
            Kind = "review",
            File = project.Path,
            Project = project.Name,
            ProjectPath = project.Path,
            Framework = project.Framework,
            Line = 1,
            Column = 1,
            Length = 0,
            Message = check.Message
        });
    }
}
