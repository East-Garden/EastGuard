using System.Text;
using System.Text.Json;

namespace EastGuard.Naming;

internal sealed record Counts(
    int Methods, int Candidates, int Filtered, int Rescored, int Truncated, int Clear, int Abstained,
    int Reviews, int? BinaryFlags);

internal sealed record Timing(
    double WorkspaceMs, double ExtractionMs, double ModelLoadMs, double InferenceMs, double TotalMs,
    long PeakBytes, long WorkerPeakBytes, int Rescored, int MinTokens, int MaxTokens, double MeanTokens);

internal sealed record Report(
    string Provider, string Revision, string InputMode, string Split, double? Threshold,
    string? Manifest, Counts Counts, Dictionary<string, int> Skips, Review[] Reviews, Metrics? Evaluation,
    Timing Cold, Timing[] Warm, Dictionary<string, int> Abstentions, bool CompilerOnly)
{
    public int Schema => 1;
    public bool Complete => true;

    public string Text()
    {
        var text = new StringBuilder();
        text.AppendLine($"Complete · {Provider} {Revision} · {InputMode} · {Split} · threshold {Threshold}");
        text.AppendLine(JsonSerializer.Serialize(Counts, Program.Json));
        text.AppendLine($"Skipped {JsonSerializer.Serialize(Skips)}");
        text.AppendLine($"Abstentions {JsonSerializer.Serialize(Abstentions)}");
        text.AppendLine($"Cold {JsonSerializer.Serialize(Cold, Program.Json)}");

        foreach (var timing in Warm)
        {
            text.AppendLine($"Warm {JsonSerializer.Serialize(timing, Program.Json)}");
        }

        if (Evaluation != null)
        {
            text.AppendLine(JsonSerializer.Serialize(Evaluation with { Cases = [] }, Program.Json));
        }

        foreach (var review in Reviews)
        {
            var id = review.Identifier;
            text.AppendLine($"{review.Project} [{review.Framework}] {review.File}({id.Line},{id.Column}) " +
                $"{review.Symbol} {review.Rule} {review.Reason}");
        }

        return text.ToString().TrimEnd();
    }
}
