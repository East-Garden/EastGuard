using System.Text.Json;
using EastGuard.Cli.Catalog;
using EastGuard.Cli.Runs;

namespace EastGuard.Cli;

internal static class HtmlReport
{
    public static void Write(string destination, object summary, AnalysisRun run, string freshness)
    {
        var path = Path.GetFullPath(destination);
        var comparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

        if (run.Inputs.Keys.Contains(path, comparer) || comparer.Equals(path, run.Target))
        {
            throw new ArgumentException("--report requires a path different from the scan inputs.");
        }

        var catalog = RuleCatalog.Current;
        var groups = freshness == "engineChanged"
            ? []
            : catalog.Active.Concat(run.ExperimentalNaming ? catalog.Experimental : []);
        var rules = groups
            .Select(group => new
            {
                group.Ids,
                group.Title,
                group.Method,
                group.Limitations,
                group.Action,
                group.Checks
            });

        // Keep the default HTML-safe encoder. Scan data can contain literal script end tags.
        var data = JsonSerializer.Serialize(new { summary, rules }, JsonSerializerOptions.Web);
        var icon = ReadAsset("eastguard-icon.svg");
        var html = ReadAsset("Report.html")
            .Replace("<!--icon-->", icon)
            .Replace("<!--data-->", data);
        var directory = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(directory);
        var temporary = Path.Combine(directory, $"{Guid.NewGuid():N}.tmp");

        try
        {
            File.WriteAllText(temporary, html);
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private static string ReadAsset(string name)
    {
        using var stream = typeof(HtmlReport).Assembly.GetManifestResourceStream($"EastGuard.Cli.Assets.{name}")
            ?? throw new InvalidDataException($"Missing report asset {name}.");
        using var reader = new StreamReader(stream);

        return reader.ReadToEnd();
    }
}
