using System.Text.Json.Serialization;
using EastGuard.Analysis.Rules;
using EastGuard.Cli.Catalog;
using Microsoft.CodeAnalysis.CSharp;

namespace EastGuard.Cli.Runs;

internal sealed class AnalysisRun
{
    public const int Format = 1;

    public int Schema { get; init; } = Format;
    public string Version { get; init; } = typeof(AnalysisRun).Assembly.GetName().Version?.ToString() ?? "dev";
    public string Engine { get; init; } = GetEngine();
    public string Standard { get; init; } = RuleCatalog.Current.Standard;
    public DateTimeOffset Started { get; init; } = DateTimeOffset.UtcNow;
    public required string Target { get; init; }
    public required string Scope { get; init; }
    public string? SdkPath { get; set; }
    public string? Profile { get; set; }
    public bool ExperimentalNaming { get; set; }
    public int ReviewedProjects { get; set; }
    public int PresentationVariants { get; set; }
    public long Milliseconds { get; set; }
    public PhaseTimings Timings { get; init; } = new();
    public int CacheHits { get; set; }
    public List<ProjectInfo> Projects { get; init; } = [];
    public List<FileResult> Files { get; init; } = [];
    public List<Finding> Findings { get; init; } = [];
    public List<string> Issues { get; init; } = [];
    public List<string> Notes { get; init; } = [];
    public Dictionary<string, string> Inputs { get; init; } = [];
    public Dictionary<string, string> ProjectInventories { get; init; } = [];
    public string[] AvailableRules { get; init; } = RuleCatalog.Current.Active
        .SelectMany(g => g.Ids)
        .Order(StringComparer.Ordinal)
        .ToArray();

    public bool Complete => Issues.Count == 0 && Files.Any(f => f.Rules.Length > 0);

    internal ArchitectureGraph? ArchitectureGraph { get; set; }

    public static string GetEngine()
    {
        var cli = typeof(AnalysisRun).Module.ModuleVersionId;
        var checks = typeof(SyntaxChecks).Module.ModuleVersionId;
        var roslyn = typeof(CSharpCompilation).Module.ModuleVersionId;

        return $"{cli}/{checks}/{roslyn}";
    }
}

internal sealed class PhaseTimings
{
    public long LoadMs { get; set; }
    public long CompilationMs { get; set; }
    public long DocumentsMs { get; set; }
    public long ValidationMs { get; set; }
}

internal sealed record ProjectInfo(string Path, string Name, string? Framework, int Documents);

internal sealed record FileResult(
    string Path,
    string Project,
    string CacheKey,
    bool Generated,
    string[] Rules,
    IReadOnlyList<Observation> Syntax,
    bool ExcludedMigration = false);

internal sealed record Finding
{
    public required string Id { get; init; }
    public required string Rule { get; init; }
    public required string Kind { get; init; }
    public required string Project { get; init; }
    public string? ProjectPath { get; init; }
    public string? Framework { get; init; }
    public required string File { get; init; }
    public required int Line { get; init; }
    public required int Column { get; init; }
    public required int Length { get; init; }
    public required string Message { get; init; }
    public string? Symbol { get; init; }
    public string? Conflict { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public EvidencePosition[]? Evidence { get; init; }
    public bool RequiresReview => Kind == "review";
}

internal sealed record EvidencePosition(int Line, int Column, int Length);
