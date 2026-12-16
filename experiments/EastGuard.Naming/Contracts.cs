using System.Collections.Immutable;

namespace EastGuard.Naming;

internal enum Label { Clear, Uncertain, Contradiction, Write, Vague }

internal enum OperationKind { Return, Call, LocalWrite, ParameterWrite, InstanceWrite, StaticWrite }

internal sealed record Fact(string Id, OperationKind Kind, string Target, string Receiver, bool IsSelf = false);

internal sealed record MethodInput(
    string CaseId,
    string Split,
    string Name,
    string ContainingType,
    ImmutableArray<string> ParameterTypes,
    string ResultType,
    ImmutableArray<Fact> Operations,
    bool Truncated = false)
{
    public int Schema => 1;
}

internal sealed record Prediction(
    string CaseId,
    Label Label,
    ImmutableArray<string> EvidenceIds,
    string? Abstention = null,
    ImmutableDictionary<Label, double>? Scores = null);

internal interface IClassifier
{
    /// <summary>Return one decision per opaque ID. An unavailable provider must fail the batch.</summary>
    Task<ImmutableArray<Prediction>> ClassifyAsync(ImmutableArray<MethodInput> inputs, CancellationToken token);
}

internal sealed record Position(int Start, int Length, int Line, int Column);

internal sealed record LocalMethod(
    string Project,
    string Framework,
    string File,
    string Symbol,
    Position Identifier,
    ImmutableDictionary<string, Position> Evidence,
    MethodInput Input,
    Roslyn.Refinement? Refinement = null);

internal sealed record Extraction(ImmutableArray<LocalMethod> Methods, ImmutableDictionary<string, int> Skips);

internal sealed record Answer(
    string Id,
    string File,
    int Start,
    string Family,
    string Split,
    Label Expected,
    ImmutableArray<string> Evidence,
    string Rationale,
    bool Ambiguous = false,
    bool Smoke = false,
    ImmutableArray<Label> Secondary = default);

internal sealed record Review(
    string Project,
    string Framework,
    string File,
    string Symbol,
    Position Identifier,
    string Rule,
    string Reason,
    ImmutableArray<Position> Evidence);
