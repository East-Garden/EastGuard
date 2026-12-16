using System.Collections.Immutable;
using EastGuard.Naming.Roslyn;

namespace EastGuard.Naming;

internal static class ResponseCheck
{
    public static void ValidateLocal(LocalMethod method, Prediction result)
    {
        var expected = RoslynClassifier.PredictLocal(method);
        var ids = result.EvidenceIds;

        if (result.CaseId != expected.CaseId || result.Label != expected.Label ||
            result.Abstention != expected.Abstention || result.Scores != null || ids.IsDefault ||
            !ids.SequenceEqual(expected.EvidenceIds) || ids.Distinct().Count() != ids.Length ||
            ids.Any(id => !method.Evidence.ContainsKey(id)) || Metrics.Positive(result.Label) == ids.IsEmpty)
        {
            throw new InvalidDataException("Local prediction does not match the bound evidence.");
        }
    }

    public static async Task<ImmutableArray<Prediction>> RunAsync(
        IClassifier classifier,
        ImmutableArray<MethodInput> inputs,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var pending = new Dictionary<string, MethodInput>(StringComparer.Ordinal);

        foreach (var input in inputs)
        {
            if (string.IsNullOrWhiteSpace(input.CaseId) || !pending.TryAdd(input.CaseId, input) ||
                input.Operations.Select(f => f.Id).Distinct().Count() != input.Operations.Length)
            {
                throw new InvalidDataException("Invalid case or evidence identifiers.");
            }
        }

        var results = await classifier.ClassifyAsync(inputs, token);
        token.ThrowIfCancellationRequested();

        if (results.IsDefault || results.Length != inputs.Length)
        {
            throw new InvalidDataException("The classifier did not return one result per method.");
        }

        var verified = new Dictionary<string, Prediction>(StringComparer.Ordinal);

        foreach (var result in results)
        {
            if (string.IsNullOrWhiteSpace(result.CaseId) || !pending.Remove(result.CaseId, out var input) ||
                !Enum.IsDefined(result.Label) ||
                result.EvidenceIds.IsDefault ||
                result.EvidenceIds.Distinct().Count() != result.EvidenceIds.Length ||
                result.EvidenceIds.Any(id => !input.Operations.Any(f => f.Id == id)) ||
                (result.Label == Label.Uncertain) != !string.IsNullOrWhiteSpace(result.Abstention) ||
                result.Label is Label.Clear or Label.Uncertain && !result.EvidenceIds.IsEmpty ||
                result.Label is not (Label.Clear or Label.Uncertain) && result.EvidenceIds.IsEmpty ||
                result.Scores?.Any(s => !Enum.IsDefined(s.Key) || !double.IsFinite(s.Value) ||
                    s.Value is < 0 or > 1) == true)
            {
                throw new InvalidDataException("Invalid classifier ID, label, evidence, abstention or score.");
            }

            verified.Add(result.CaseId, result);
        }

        return [.. inputs.Select(i => verified[i.CaseId])];
    }
}
