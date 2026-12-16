using System.Text.RegularExpressions;
using EastGuard.Cli.Catalog;
using EastGuard.Cli.Runs;
using Microsoft.CodeAnalysis.Text;

namespace EastGuard.Cli.Scanning;

// Only inspect simple start tags. Keep offsets stable when skipping markup and Razor comments.
internal static class ComponentScan
{
    private static readonly Regex Comments = new(@"@\*[\s\S]*?\*@|<!--[\s\S]*?-->", RegexOptions.NonBacktracking);
    private static readonly Regex Tag = new(
        """<([A-Za-z][\w.:-]*)(?:\s+(?:[^<>"']|"[^"]*"|'[^']*')*)?/?>""",
        RegexOptions.NonBacktracking);
    private static readonly Regex Attribute = new(
        """\s+([@\w:-]+)\s*=\s*("[^"]*"|'[^']*'|[^\s>]+)""",
        RegexOptions.NonBacktracking);
    private static readonly string[] Roles = ["Page", "Component", "Form", "Modal", "Table", "Select"];

    public static void Analyze(
        AnalysisRun run,
        string path,
        SourceText text,
        ProjectInfo? project,
        bool paired,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var name = Path.GetFileNameWithoutExtension(path);

        if (name.StartsWith('_'))
        {
            return;
        }

        var rules = RuleCatalog.Current.Active.Where(g => g.Scope == "razor")
            .SelectMany(g => g.Ids)
            .ToArray();
        run.Files.Add(new FileResult(path, project?.Name ?? "", "", false, rules, []));
        var source = Comments.Replace(text.ToString(), m => new string(' ', m.Length));

        if (!Roles.Any(s => name.EndsWith(s, StringComparison.Ordinal)))
        {
            Add(run, project, path, text, "BLZ-06", 0, 0);
        }

        var code = source.IndexOf("@code", StringComparison.Ordinal);

        if (paired && code >= 0)
        {
            Add(run, project, path, text, "BLZ-01", code, 5);
        }

        var inject = source.IndexOf("@inject ", StringComparison.Ordinal);

        if (inject >= 0 && source.Contains("[Parameter]") && source.Contains("OnInitializedAsync"))
        {
            Add(run, project, path, text, "BLZ-03", inject, 7);
        }

        var markup = code < 0 ? source : source[..code];

        foreach (Match tag in Tag.Matches(markup))
        {
            token.ThrowIfCancellationRequested();
            var element = tag.Groups[1].Value;
            var attributes = Attribute.Matches(tag.Value).ToArray();
            var names = attributes.Select(a => a.Groups[1].Value)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            if (tag.Value.Contains('\n') && attributes.Length > 0 && BadLayout(tag, attributes, text))
            {
                Add(run, project, path, text, "UI-01", tag.Index, tag.Length);
            }

            if (element == "input" && !names.Overlaps(["id", "aria-label", "aria-labelledby"]))
            {
                Add(run, project, path, text, "UI-05", tag.Index, tag.Length);
            }

            if (names.Contains("@bind-Value") && names.Contains("ValueChanged"))
            {
                Add(run, project, path, text, "FORM-03", tag.Index, tag.Length);
            }

            if (element is "button" or "input" &&
                attributes.Any(a => a.Groups[1].Value == "type" && a.Groups[2].Value.Trim('"', '\'') == "submit") &&
                attributes.Any(a => a.Groups[1].Value == "disabled" &&
                    a.Groups[2].Value.Contains("valid", StringComparison.OrdinalIgnoreCase)))
            {
                Add(run, project, path, text, "FORM-07", tag.Index, tag.Length);
            }
        }
    }

    private static bool BadLayout(Match tag, Match[] attributes, SourceText text)
    {
        var previous = text.Lines.GetLinePosition(tag.Index);

        foreach (var attribute in attributes)
        {
            var current = text.Lines.GetLinePosition(tag.Index + attribute.Groups[1].Index);

            if (previous.Line == current.Line || current.Character == 0)
            {
                return true;
            }

            previous = current;
        }

        return previous.Line != text.Lines.GetLinePosition(tag.Index + tag.Length - 1).Line;
    }

    private static void Add(
        AnalysisRun run,
        ProjectInfo? project,
        string path,
        SourceText text,
        string rule,
        int start,
        int length)
    {
        var check = RuleCatalog.Current.GetRule(rule).Checks.Single();
        var position = text.Lines.GetLinePosition(start);
        run.Findings.Add(new Finding
        {
            Id = check.Id,
            Rule = rule,
            Kind = "review",
            File = path,
            Project = project?.Name ?? "",
            ProjectPath = project?.Path,
            Framework = project?.Framework,
            Line = position.Line + 1,
            Column = position.Character + 1,
            Length = length,
            Message = check.Message
        });
    }
}
