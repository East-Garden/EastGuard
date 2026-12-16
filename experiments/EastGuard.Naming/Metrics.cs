using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace EastGuard.Naming;

internal sealed record Outcome(
    string Id, Label Expected, ImmutableArray<Label> Secondary, bool Ambiguous,
    Label? Predicted, bool Flagged, Label? Roslyn, bool Excluded, bool Candidate,
    bool Lookup, bool EvidenceMatched, double? Cosine,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Change = null);

internal sealed record Estimate(double Rate, double Lower, double Upper)
{
    public static Estimate? Wilson(int successes, int total)
    {
        if (total == 0)
        {
            return null;
        }

        const double z = 1.959963984540054;
        var rate = (double)successes / total;
        var center = rate + z * z / (2 * total);
        var width = z * Math.Sqrt((rate * (1 - rate) + z * z / (4 * total)) / total);
        var scale = 1 + z * z / total;

        return new Estimate(rate, Math.Max(0, (center - width) / scale), Math.Min(1, (center + width) / scale));
    }
}

internal sealed record Quality(
    int Tp, int Fp, int Fn, int Tn, Estimate? Precision, Estimate? Recall, Estimate? Accuracy,
    double? FalsePer100, int AddedTrue, int LostTrue, int AddedFalse, int RemovedFalse);

internal sealed record Metrics(
    int Labeled, int Ambiguous, int Excluded, int Abstained, int CandidateMisses, int EvidenceMismatches,
    int LookupReviews, int LookupOverlap, Dictionary<string, Quality> Results, Outcome[] Cases)
{
    public static Metrics Calculate(Outcome[] cases, bool binary)
    {
        var scored = cases.Where(c => !c.Ambiguous).ToArray();
        var results = new Dictionary<string, Quality> { ["overall"] = Measure(scored, null) };

        if (!binary)
        {
            foreach (var label in new[] { Label.Contradiction, Label.Write, Label.Vague })
            {
                results[Explanations.Rule(label)] = Measure(scored, label);
            }
        }

        return new Metrics(scored.Length, cases.Length - scored.Length, cases.Count(c => c.Excluded),
            scored.Count(c => c.Predicted == Label.Uncertain), scored.Count(c => Positive(c.Expected) && !c.Candidate),
            scored.Count(c => c.Flagged && !c.EvidenceMatched), scored.Count(c => c.Lookup),
            scored.Count(c => c.Lookup && c.Flagged), results, cases);
    }

    public static bool Positive(Label? label) => label is Label.Contradiction or Label.Write or Label.Vague;

    public static double Calibrate(Outcome[] cases)
    {
        var data = cases.Where(c => !c.Ambiguous && c.Cosine.HasValue).ToArray();
        var positives = data.Count(c => Positive(c.Expected));

        if (positives == 0 || positives == data.Length)
        {
            throw new InvalidDataException("Calibration needs both clear and review cases.");
        }

        // Maximize binary F1, breaking ties in favor of fewer reviews.
        return data.Select(c => c.Cosine!.Value)
            .Distinct()
            .Order()
            .OrderByDescending(t => 2.0 * data.Count(c => c.Cosine <= t && Positive(c.Expected)) /
                (positives + data.Count(c => c.Cosine <= t)))
            .First();
    }

    private static Quality Measure(Outcome[] data, Label? label)
    {
        var tp = 0;
        var fp = 0;
        var fn = 0;
        var addedTrue = 0;
        var lostTrue = 0;
        var addedFalse = 0;
        var removedFalse = 0;

        foreach (var item in data)
        {
            var expected = label == null ? Positive(item.Expected) : item.Expected == label;
            var predicted = label == null ? item.Flagged : item.Predicted == label;
            var previous = label == null ? Positive(item.Roslyn) : item.Roslyn == label;
            tp += expected && predicted ? 1 : 0;
            fp += !expected && predicted ? 1 : 0;
            fn += expected && !predicted ? 1 : 0;
            addedTrue += expected && predicted && !previous ? 1 : 0;
            lostTrue += expected && !predicted && previous ? 1 : 0;
            addedFalse += !expected && predicted && !previous ? 1 : 0;
            removedFalse += !expected && !predicted && previous ? 1 : 0;
        }

        var tn = data.Length - tp - fp - fn;

        return new Quality(tp, fp, fn, tn, Estimate.Wilson(tp, tp + fp), Estimate.Wilson(tp, tp + fn),
            Estimate.Wilson(tp + tn, data.Length), data.Length == 0 ? null : fp * 100.0 / data.Length,
            addedTrue, lostTrue, addedFalse, removedFalse);
    }
}
