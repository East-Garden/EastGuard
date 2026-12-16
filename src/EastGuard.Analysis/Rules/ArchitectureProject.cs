namespace EastGuard.Analysis.Rules;

public sealed record ArchitectureProject(
    string Path, string Name, string? Framework, string Label, string Role, int[] References);
