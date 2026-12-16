using System.Collections.Immutable;
using EastGuard.Naming.Providers.Laya;
using EastGuard.Naming.Providers.UniXcoder;
using EastGuard.Naming.Roslyn;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace EastGuard.Naming;

internal sealed record Decisions(
    ImmutableArray<Prediction> Predictions, Similarity[] Scores, int Filtered, int Rescored, int[] Tokens);

internal sealed class Scoring(Settings settings) : IDisposable
{
    private LayaClassifier? _laya;
    private Encoder? _encoder;

    public string Revision => settings.Provider == "roslyn-next"
        ? $"facts-v2/{settings.Changes}"
        : _laya?.Revision ?? (_encoder == null ? "facts-v1" : Encoder.Revision);
    public long EncoderPeak => _encoder?.PeakBytes ?? 0;

    public async Task InitializeAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        if (settings.Provider is "laya" or "hybrid" or "independent")
        {
            _laya = new LayaClassifier(settings.Directory!, settings.Provider == "independent", settings.Threshold!.Value);
        }
        else if (settings.Provider == "unixcoder")
        {
            _encoder = await Encoder.OpenAsync(settings.Directory!, token);
        }
    }

    public async Task<Decisions> ClassifyAsync(LocalMethod[] methods, Suite? suite, CancellationToken token)
    {
        if (_encoder != null)
        {
            var pairs = Pairs(methods, suite!, token);
            var scores = await _encoder.RankAsync(pairs, token);

            var lengths = scores.SelectMany(s => new[] { s.NameTokens, s.BodyTokens });

            return new Decisions([], scores, 0, scores.Length, [.. lengths]);
        }

        if (settings.Provider == "roslyn-next")
        {
            var local = ImmutableArray.CreateBuilder<Prediction>(methods.Length);

            foreach (var method in methods)
            {
                token.ThrowIfCancellationRequested();
                var result = RoslynClassifier.PredictLocal(method);
                ResponseCheck.ValidateLocal(method, result);
                local.Add(result);
            }

            return new Decisions(local.MoveToImmutable(), [], 0, methods.Length, []);
        }

        var inputs = methods.Select(m => m.Input)
            .Where(i => settings.Provider != "hybrid" || RoslynClassifier.IsCandidate(i))
            .ToImmutableArray();
        IClassifier classifier = _laya != null ? _laya : new RoslynClassifier();
        var predictions = await ResponseCheck.RunAsync(classifier, inputs, token);

        return new Decisions(predictions, [], methods.Length - inputs.Length, _laya?.LastRescored ?? inputs.Length,
            _laya?.LastTokenCounts.ToArray() ?? []);
    }

    public void Dispose()
    {
        _laya?.Dispose();
        _encoder?.Dispose();
    }

    private static IEnumerable<Pair> Pairs(LocalMethod[] methods, Suite suite, CancellationToken token)
    {
        // Only consume the in-memory, known synthetic templates, never a body from a user's workspace.
        var trees = suite.Sources.ToDictionary(f => f.Key,
            f => CSharpSyntaxTree.ParseText(f.Value, cancellationToken: token).GetRoot(token));

        foreach (var method in methods)
        {
            var identifier = trees[method.File].FindToken(method.Identifier.Start);

            if (identifier.Parent is not MethodDeclarationSyntax declaration ||
                identifier.ValueText != method.Input.Name)
            {
                throw new InvalidDataException("Synthetic method identity mismatch.");
            }

            yield return Pair.Mask(method.Input.CaseId, declaration);
        }
    }
}
