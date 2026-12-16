using EastGuard.Cli.Catalog;
using EastGuard.Cli.Runs;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace EastGuard.Cli.Scanning;

internal static class ProjectReviews
{
    public static void Analyze(AnalysisRun run, Runs.ProjectInfo project, CompilationOptions options)
    {
        run.ReviewedProjects++;

        if (Path.GetFileNameWithoutExtension(project.Path).Split('.').Length < 3)
        {
            Add(run, project, "ARK-01");
        }

        if (options is CSharpCompilationOptions csharp &&
            (csharp.NullableContextOptions != NullableContextOptions.Enable ||
             csharp.GeneralDiagnosticOption != ReportDiagnostic.Error &&
             csharp.SpecificDiagnosticOptions.GetValueOrDefault("CS8602") != ReportDiagnostic.Error))
        {
            Add(run, project, "NULL-04");
        }
    }

    private static void Add(AnalysisRun run, Runs.ProjectInfo project, string rule)
    {
        var check = RuleCatalog.Current.GetRule(rule).Checks.Single();
        run.Findings.Add(new Finding
        {
            Id = check.Id,
            Rule = rule,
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
