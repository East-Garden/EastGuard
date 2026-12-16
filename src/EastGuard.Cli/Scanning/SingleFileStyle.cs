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
        var varKeys = new[]
        {
            "csharp_style_var_for_built_in_types",
            "csharp_style_var_when_type_is_apparent",
            "csharp_style_var_elsewhere"
        };
        var explicitTypes = varKeys.Any(key =>
            options.GetValueOrDefault(key)?.Split(':')[0].Trim()
                .Equals("false", StringComparison.OrdinalIgnoreCase) == true);

        return new FileStyle(
            options.GetValueOrDefault(FileStyle.GeneratedKey),
            options.GetValueOrDefault(FileStyle.BracesKey),
            options.GetValueOrDefault(FileStyle.NamespaceKey),
            options.GetValueOrDefault("indent_style"),
            options.GetValueOrDefault("indent_size"),
            options.GetValueOrDefault("csharp_new_line_before_open_brace"),
            explicitTypes);
    }
}
