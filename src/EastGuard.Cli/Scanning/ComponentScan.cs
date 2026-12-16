using EastGuard.Analysis.Rules;
using EastGuard.Cli.Catalog;
using EastGuard.Cli.Runs;
using Microsoft.CodeAnalysis.Text;

namespace EastGuard.Cli.Scanning;

internal static class ComponentScan
{
    public static void Analyze(
        AnalysisRun run,
        string path,
        SourceText text,
        ProjectInfo? project,
        bool paired,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!ComponentChecks.IsComponent(path))
        {
            return;
        }

        var rules = RuleCatalog.Current.Active.Where(group => group.Scope == "razor")
            .SelectMany(group => group.Ids)
            .ToArray();
        run.Files.Add(new FileResult(path, project?.Name ?? "", "", false, rules, []));
        var result = ComponentChecks.Analyze(path, text, paired, cancellationToken);

        if (!result.Complete)
        {
            run.Issues.Add($"Razor markup scan timed out – {path}");
        }

        foreach (var observation in result.Observations)
        {
            var group = RuleCatalog.Current.GetRule(observation.Id);
            var check = group.Checks.Single();
            var position = text.Lines.GetLinePosition(observation.Start);
            run.Findings.Add(new Finding
            {
                Id = check.Id,
                Rule = group.Ids.Single(),
                Kind = "review",
                File = path,
                Project = project?.Name ?? "",
                ProjectPath = project?.Path,
                Framework = project?.Framework,
                Line = position.Line + 1,
                Column = position.Character + 1,
                Length = observation.Length,
                Message = check.Message
            });
        }
    }
}
