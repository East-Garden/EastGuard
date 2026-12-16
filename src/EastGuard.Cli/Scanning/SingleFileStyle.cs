using EastGuard.Analysis.Rules;
using EastGuard.Cli.Runs;
using Microsoft.CodeAnalysis;

namespace EastGuard.Cli.Scanning;

internal static class SingleFileStyle
{
    public static FileStyle Load(AnalysisRun run)
    {
        var configs = new List<AnalyzerConfig>();

        for (var folder = new FileInfo(run.Target).Directory; folder != null; folder = folder.Parent)
        {
            var path = Path.Combine(folder.FullName, ".editorconfig");

            if (!File.Exists(path))
            {
                run.Inputs[path] = "";

                continue;
            }

            run.Inputs[path] = InputHash.Read(path);
            var config = AnalyzerConfig.Parse(File.ReadAllText(path), path);
            configs.Add(config);
        }

        var set = AnalyzerConfigSet.Create(configs);
        var result = set.GetOptionsForSourcePath(run.Target);
        run.Issues.AddRange(result.Diagnostics.Select(d => d.Id));
        var options = result.AnalyzerOptions;

        return new FileStyle(
            options.GetValueOrDefault(FileStyle.GeneratedKey),
            options.GetValueOrDefault(FileStyle.BracesKey),
            options.GetValueOrDefault(FileStyle.NamespaceKey));
    }
}
