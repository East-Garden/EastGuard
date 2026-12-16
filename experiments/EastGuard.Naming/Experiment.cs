using System.Diagnostics;
using EastGuard.Naming.Roslyn;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace EastGuard.Naming;

internal static class Experiment
{
    public static async Task<Report> RunAsync(Settings settings, CancellationToken token)
    {
        using var scoring = new Scoring(settings);
        var times = new List<Timing>();
        Report? report = null;

        for (var index = 0; index <= settings.Repeat; index++)
        {
            var clock = Stopwatch.StartNew();
            var suite = settings.Command switch
            {
                "benchmark" => Suite.Workload(settings.Path, settings.Size, edit: index % 2 == 1),
                "evaluate" => Suite.Load(settings.Path, settings.Split),
                _ => null
            };
            var workspace = new Workspace(suite?.Project ?? settings.Path, settings.Split, suite, settings.Changes);
            var phase = Stopwatch.StartNew();
            var baseline = settings.Provider == "none";
            await workspace.LoadAsync(baseline, token, settings.CompilerOnly);
            var workspaceMs = phase.Elapsed.TotalMilliseconds;
            var methods = SelectMethods(workspace, suite);

            if (!baseline && settings.Size != 0 && methods.Length != settings.Size)
            {
                throw new InvalidDataException("Unexpected benchmark method count.");
            }

            phase.Restart();

            if (index == 0)
            {
                await scoring.InitializeAsync(token);
            }

            var loadMs = index == 0 && settings.Directory != null ? phase.Elapsed.TotalMilliseconds : 0;
            phase.Restart();
            var decisions = baseline
                ? new Decisions([], [], 0, 0, [])
                : await scoring.ClassifyAsync(methods, suite, token);
            var inferenceMs = baseline ? 0 : phase.Elapsed.TotalMilliseconds;
            var snapshot = Summarize(settings, suite, workspace, methods, decisions, scoring.Revision);
            token.ThrowIfCancellationRequested();
            workspace.VerifyFresh();

            if (settings.Command == "evaluate" && Suite.Load(settings.Path, settings.Split).Digest != suite!.Digest)
            {
                throw new InvalidDataException("Fixture data changed during scoring.");
            }

            using var process = Process.GetCurrentProcess();
            var lengths = decisions.Tokens;
            var timing = new Timing(workspaceMs, workspace.ExtractionMs, loadMs, inferenceMs,
                clock.Elapsed.TotalMilliseconds, process.PeakWorkingSet64, scoring.EncoderPeak, decisions.Rescored,
                lengths.Length == 0 ? 0 : lengths.Min(), lengths.Length == 0 ? 0 : lengths.Max(),
                lengths.Length == 0 ? 0 : lengths.Average());

            if (index == 0)
            {
                report = snapshot with { Cold = timing };
            }
            else
            {
                times.Add(timing);
            }
        }

        return report! with { Warm = [.. times] };
    }

    private static LocalMethod[] SelectMethods(Workspace workspace, Suite? suite)
    {
        var selected = suite?.Key.Select(a => (a.File, a.Start)).ToHashSet();

        return workspace.Methods
            .Where(m => selected == null || selected.Count == 0 || selected.Contains((m.File, m.Identifier.Start)))
            .OrderBy(m => m.Project, StringComparer.Ordinal)
            .ThenBy(m => m.Framework, StringComparer.Ordinal)
            .ThenBy(m => m.File, StringComparer.Ordinal)
            .ThenBy(m => m.Identifier.Start)
            .ToArray();
    }

    private static Report Summarize(
        Settings settings, Suite? suite, Workspace workspace, LocalMethod[] methods, Decisions decisions, string revision)
    {
        var byId = methods.ToDictionary(m => m.Input.CaseId);
        var reviews = decisions.Predictions
            .Where(p => Metrics.Positive(p.Label))
            .Select(p => Explanations.Resolve(byId[p.CaseId], p))
            .ToArray();
        var threshold = settings.Threshold;
        Metrics? metrics = null;
        var binary = settings.Provider == "unixcoder";

        if (suite is { Key.Length: > 0 })
        {
            var cases = Outcomes(suite, methods, decisions, workspace);

            if (binary)
            {
                threshold ??= Metrics.Calibrate(cases);
                cases = [.. cases.Select(c => c with { Flagged = c.Cosine <= threshold })];
            }

            metrics = Metrics.Calculate(cases, binary);
        }

        var counts = new Counts(methods.Length, methods.Count(m => RoslynClassifier.IsCandidate(m.Input)),
            decisions.Filtered, decisions.Rescored, methods.Count(m => m.Input.Truncated),
            decisions.Predictions.Count(p => p.Label == Label.Clear),
            decisions.Predictions.Count(p => p.Label == Label.Uncertain), reviews.Length,
            binary ? metrics?.Cases.Count(c => c.Flagged) : null);
        var abstentions = decisions.Predictions.Where(p => p.Label == Label.Uncertain)
            .GroupBy(p => p.Abstention!)
            .ToDictionary(g => g.Key, g => g.Count());
        var mode = settings.Provider switch
        {
            "none" => "workspace",
            "unixcoder" => "synthetic-masked-body",
            "independent" => "separate-signature-and-facts",
            "hybrid" => "candidate-facts",
            "roslyn-next" => "local-bound-operations",
            _ => "facts"
        };

        return new Report(settings.Provider, revision, mode, settings.Split, threshold, suite?.Digest,
            counts, workspace.Skips, reviews, metrics, null!, [], abstentions, settings.CompilerOnly);
    }

    private static Outcome[] Outcomes(Suite suite, LocalMethod[] methods, Decisions decisions, Workspace workspace)
    {
        var indexed = methods.ToDictionary(m => (m.File, m.Identifier.Start));
        var predictions = decisions.Predictions.ToDictionary(p => p.CaseId);
        var scores = decisions.Scores.ToDictionary(s => s.Id);
        var outcomes = new List<Outcome>();

        foreach (var answer in suite.Key)
        {
            indexed.TryGetValue((answer.File, answer.Start), out var method);
            var id = method?.Input.CaseId ?? "";
            var result = predictions.GetValueOrDefault(id);
            var flagged = Metrics.Positive(result?.Label);
            var source = suite.Sources[answer.File];
            var matched = !flagged || EvidenceMatches(method!, result!, source, answer.Evidence);
            var candidate = method != null && RoslynClassifier.IsCandidate(method.Input);
            var lookup = method != null && workspace.HasLookupReview(method);
            var previous = method == null ? null : RoslynClassifier.Predict(method.Input);
            outcomes.Add(new Outcome(answer.Id, answer.Expected, answer.Secondary, answer.Ambiguous,
                result?.Label, flagged, previous?.Label, method == null, candidate, lookup, matched,
                scores.GetValueOrDefault(id)?.Cosine, method?.Refinement?.Change.ToString()));
        }

        return [.. outcomes];
    }

    internal static bool EvidenceMatches(LocalMethod method, Prediction result, string source,
        IReadOnlyCollection<string> anchors)
    {
        var fragments = result.EvidenceIds.Select(e => method.Evidence[e])
            .Select(span => source.Substring(span.Start, span.Length));

        if (method.Refinement == null)
        {
            return fragments.Any(f => anchors.Any(a => f.Contains(a, StringComparison.Ordinal)));
        }

        // Validate every decisive site independently. An outer ToArray is contextual only.
        var wrapped = method.Refinement.Change is Change.OrderArray or Change.SkipArray;
        return fragments.Where((_, index) => !wrapped || index % 2 == 0).All(fragment =>
        {
            var expression = SyntaxFactory.ParseExpression(fragment);
            var decisive = expression switch
            {
                InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax member } => member.Name,
                InvocationExpressionSyntax invocation => invocation.Expression,
                MemberAccessExpressionSyntax member => member.Name,
                _ => expression
            };
            return decisive.DescendantTokens().Any(t => anchors.Contains(t.ValueText));
        });
    }
}
