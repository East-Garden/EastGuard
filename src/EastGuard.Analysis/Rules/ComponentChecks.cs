using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis.Text;

namespace EastGuard.Analysis.Rules;

// Inspect simple start tags and preserve offsets when masking comments.
public static class ComponentChecks
{
    private static readonly TimeSpan MatchTimeout = TimeSpan.FromSeconds(1);
    private static readonly Regex Comments = new(
        @"@\*[\s\S]*?\*@|<!--[\s\S]*?-->", RegexOptions.None, MatchTimeout);
    private static readonly Regex Tag = new(
        """<([A-Za-z][\w.:-]*)(?:\s+(?>[^<>"']|"[^"]*"|'[^']*')*)?/?>""",
        RegexOptions.None, MatchTimeout);
    private static readonly Regex Attribute = new(
        """\s+([@\w:-]+)\s*=\s*("[^"]*"|'[^']*'|[^\s>]+)""",
        RegexOptions.None, MatchTimeout);
    private static readonly string[] Roles = ["Page", "Component", "Form", "Modal", "Table", "Select"];

    public static bool IsComponent(string path)
    {
        return Path.GetExtension(path).Equals(".razor", StringComparison.OrdinalIgnoreCase) &&
            !Path.GetFileNameWithoutExtension(path).StartsWith("_", StringComparison.Ordinal);
    }

    public static ComponentAnalysis Analyze(
        string path, SourceText text, bool paired, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var observations = new List<Observation>();
        var name = Path.GetFileNameWithoutExtension(path);

        if (!Roles.Any(suffix => name.EndsWith(suffix, StringComparison.Ordinal)))
        {
            observations.Add(new Observation("EG0229", 0, 0));
        }

        try
        {
            var source = Comments.Replace(text.ToString(), match => new string(' ', match.Length));
            var code = source.IndexOf("@code", StringComparison.Ordinal);

            if (paired && code >= 0)
            {
                observations.Add(new Observation("EG0224", code, 5));
            }

            var inject = source.IndexOf("@inject ", StringComparison.Ordinal);

            if (inject >= 0 && source.Contains("[Parameter]") && source.Contains("OnInitializedAsync"))
            {
                observations.Add(new Observation("EG0226", inject, 7));
            }

            var markup = code < 0 ? source : source.Substring(0, code);

            for (var tag = Tag.Match(markup); tag.Success; tag = tag.NextMatch())
            {
                cancellationToken.ThrowIfCancellationRequested();
                CheckTag(tag, text, observations);
            }
        }
        catch (RegexMatchTimeoutException)
        {
            return new ComponentAnalysis(observations, Complete: false);
        }

        return new ComponentAnalysis(observations, Complete: true);
    }

    private static void CheckTag(Match tag, SourceText text, List<Observation> observations)
    {
        var element = tag.Groups[1].Value;
        var attributes = Attribute.Matches(tag.Value)
            .Cast<Match>()
            .ToArray();
        var names = new HashSet<string>(
            attributes.Select(attribute => attribute.Groups[1].Value), StringComparer.OrdinalIgnoreCase);

        if (tag.Value.IndexOf('\n') >= 0 && attributes.Length > 0 && BadLayout(tag, attributes, text))
        {
            observations.Add(new Observation("EG0248", tag.Index, tag.Length));
        }

        if (element == "input" && !names.Overlaps(["id", "aria-label", "aria-labelledby"]))
        {
            observations.Add(new Observation("EG0252", tag.Index, tag.Length));
        }

        if (names.Contains("@bind-Value") && names.Contains("ValueChanged"))
        {
            observations.Add(new Observation("EG0237", tag.Index, tag.Length));
        }

        if (element is "button" or "input" &&
            attributes.Any(a => a.Groups[1].Value == "type" && a.Groups[2].Value.Trim('"', '\'') == "submit") &&
            attributes.Any(a => a.Groups[1].Value == "disabled" &&
                a.Groups[2].Value.IndexOf("valid", StringComparison.OrdinalIgnoreCase) >= 0))
        {
            observations.Add(new Observation("EG0241", tag.Index, tag.Length));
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
}

public sealed record ComponentAnalysis(IReadOnlyList<Observation> Observations, bool Complete);
