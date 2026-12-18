using System.Text.Json;

namespace EastGuard.Cli.Catalog;

internal sealed record RuleCatalog(string Standard, string SourceSha256, RuleGroup[] Groups)
{
    public static RuleCatalog Current { get; } = Load();

    public RuleGroup[] Experimental { get; init; } = [];

    public IEnumerable<RuleGroup> Active => Groups.Where(g => g.Checks.Length > 0);

    public RuleGroup GetRule(string id)
    {
        foreach (var group in Groups.Concat(Experimental))
        {
            if (group.Ids.Contains(id, StringComparer.OrdinalIgnoreCase) ||
                group.Checks.Any(c => c.Id.Equals(id, StringComparison.OrdinalIgnoreCase)))
            {
                return group;
            }
        }

        throw new ArgumentException($"Unknown rule or diagnostic ID {id}.");
    }

    private static RuleCatalog Load()
    {
        var assembly = typeof(RuleCatalog).Assembly;
        using var stream = assembly.GetManifestResourceStream("EastGuard.Cli.Catalog.Rules.json")
            ?? throw new InvalidDataException("Missing rule catalog.");

        return JsonSerializer.Deserialize<RuleCatalog>(stream, JsonSerializerOptions.Web)
            ?? throw new InvalidDataException("Empty rule catalog.");
    }
}

internal sealed record RuleGroup(string[] Ids, string Title, string Classification, string Method)
{
    public string Scope { get; init; } = "syntax";
    internal bool CanReportViolation => !ReviewOnly && Classification != "S";
    public bool SyntaxReview { get; init; }
    public bool ReviewOnly { get; init; }
    public string Status { get; init; } = "unimplemented";
    public string Exceptions { get; init; } = "Pending review.";
    public string Limitations { get; init; } = "No check implemented.";
    public string? Action { get; init; }
    public string Tests { get; init; } = "none";
    public bool CanFix { get; init; }
    public Check[] Checks { get; init; } = [];
}

internal sealed record Check(string Id, string Message, string Reason, bool ReviewOnly = false);
