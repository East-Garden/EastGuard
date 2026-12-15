namespace EastGuard.Analysis.Rules;

/// <summary>The check ID and a zero-based span in UTF-16 code units within the source text.</summary>
public sealed record Observation(string Id, int Start, int Length);
