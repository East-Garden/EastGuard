using System.Text.Json;
using System.Text.Json.Serialization;

namespace EastGuard.Cli.Catalog;

internal sealed record RuleCatalog(string Standard, string SourceSha256, RuleGroup[] Groups)
{
    public static RuleCatalog Current { get; } = Load();

    public RuleGroup[] Experimental { get => field ?? []; init; }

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

        return JsonSerializer.Deserialize(stream, CatalogContext.Default.RuleCatalog)
            ?? throw new InvalidDataException("Empty rule catalog.");
    }
}

internal sealed record RuleGroup(string[] Ids, string Title, string Classification, string Method)
{
    // Source-generated JSON passes null for omitted init properties. Preserve the catalog defaults.
    public string Scope { get => field ?? "syntax"; init; }
    internal bool CanReportViolation => !ReviewOnly && Classification != "S";
    public bool SyntaxReview { get; init; }
    public bool ReviewOnly { get; init; }
    public string Status { get => field ?? "unimplemented"; init; }
    public string Exceptions { get => field ?? "Pending review."; init; }
    public string Limitations { get => field ?? "No check implemented."; init; }
    public string? Action { get; init; }
    public string Tests { get => field ?? "none"; init; }
    public bool CanFix { get; init; }
    public Check[] Checks { get => field ?? []; init; }
}

internal sealed record Check(string Id, string Message, string Reason, bool ReviewOnly = false);

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(RuleCatalog))]
internal partial class CatalogContext : JsonSerializerContext;
