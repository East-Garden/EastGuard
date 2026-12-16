using System.Collections.Immutable;
using System.Text.RegularExpressions;
using EastGuard.Naming.Roslyn;

namespace EastGuard.Naming.Providers.Laya;

internal sealed class LayaClassifier : IClassifier, IDisposable
{
    public const int BatchSize = 8;
    public const int Threads = 4;
    private const int CharacterLimit = 4096;

    private static readonly Prompt Joint = new("How does this C# method name describe its behavior?",
        ["clear match", "query hides a write", "returns the opposite", "too vague", "uncertain"]);
    private static readonly ImmutableArray<Label> Labels =
        [Label.Clear, Label.Write, Label.Contradiction, Label.Vague, Label.Uncertain];
    private static readonly ImmutableArray<string> Intents =
    [
        "read or check", "write or save", "maximum", "minimum", "first", "last", "sum", "difference",
        "other specific task", "unclear"
    ];

    private static readonly Prompt Name = new("What does this C# method name promise?", Intents);
    private static readonly Prompt Behavior = new("What do these C# operations do?", Intents);

    private readonly ILayaSession _session;
    private readonly bool _independent;
    private readonly double _threshold;

    public string Revision { get; }
    public ImmutableArray<int> LastTokenCounts { get; private set; } = [];
    public int LastRescored => LastTokenCounts.Length / (_independent ? 2 : 1);

    public LayaClassifier(string modelDirectory, bool independent, double threshold)
    {
        ValidateThreshold(threshold);
        _independent = independent;
        _threshold = threshold;
#if LAYA_SDK
        Revision = LayaFiles.Verify(modelDirectory);
        _session = new LayaSession(modelDirectory);
#else
        throw new InvalidOperationException("Build the runner with LayaSdkDir set to the prepared laya-dotnet folder.");
#endif
    }

    internal LayaClassifier(ILayaSession session, bool independent, double threshold)
    {
        ValidateThreshold(threshold);
        _session = session;
        _independent = independent;
        _threshold = threshold;
        Revision = "test";
    }

    public Task<ImmutableArray<Prediction>> ClassifyAsync(ImmutableArray<MethodInput> inputs, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        LastTokenCounts = [];
        var tokens = ImmutableArray.CreateBuilder<int>();
        var decisions = new Prediction[inputs.Length];
        var pending = new List<Request>();

        for (var index = 0; index < inputs.Length; index++)
        {
            token.ThrowIfCancellationRequested();
            var input = inputs[index];

            if (input.Truncated)
            {
                decisions[index] = Abstain(input, "Truncated method facts.");

                continue;
            }

            var request = new Request(index, Signature(input), Operations(input));

            if (request.Length > CharacterLimit)
            {
                decisions[index] = Abstain(input, "Laya input exceeds the character limit.");

                continue;
            }

            pending.Add(request);
        }

        // Similar lengths reduce ONNX padding. Restore the caller's order using the original index.
        foreach (var batch in pending.OrderBy(p => p.Length).Chunk(BatchSize))
        {
            var first = _independent
                ? Ask(Name, [.. batch.Select(r => r.Signature)], token)
                : Ask(Joint, [.. batch.Select(r => $"{r.Signature}\n{r.Operations}")], token);
            var second = _independent ? Ask(Behavior, [.. batch.Select(r => r.Operations)], token) : [];

            for (var i = 0; i < batch.Length; i++)
            {
                var index = batch[i].Index;
                tokens.Add(first[i].Tokens);

                if (_independent)
                {
                    tokens.Add(second[i].Tokens);
                    decisions[index] = Decide(inputs[index], first[i], second[i]);
                }
                else
                {
                    decisions[index] = Decide(inputs[index], first[i], null);
                }
            }
        }

        token.ThrowIfCancellationRequested();
        LastTokenCounts = tokens.ToImmutable();

        return Task.FromResult(decisions.ToImmutableArray());
    }

    public void Dispose() => _session.Dispose();

    private ImmutableArray<Choice> Ask(Prompt prompt, string[] states, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var answers = _session.Predict(prompt, states);
        token.ThrowIfCancellationRequested();

        if (answers.IsDefault || answers.Length != states.Length)
        {
            throw new InvalidDataException("Laya returned an incomplete batch.");
        }

        foreach (var answer in answers)
        {
            var option = prompt.Options.IndexOf(answer.Value);

            if (option < 0 || answer.Tokens is < 1 or > 1024 || answer.Scores.IsDefault ||
                answer.Scores.Length != prompt.Options.Length ||
                answer.Scores.Any(p => !double.IsFinite(p) || p is < 0 or > 1) ||
                Math.Abs(answer.Scores.Sum() - 1) > 0.001 ||
                answer.Scores[option] != answer.Confidence || answer.Scores.Max() != answer.Confidence)
            {
                throw new InvalidDataException("Laya returned an inconsistent choice.");
            }
        }

        return answers;
    }

    private Prediction Decide(MethodInput input, Choice first, Choice? second)
    {
        if (first.Truncated || second?.Truncated == true)
        {
            return Abstain(input, "Laya tokenizer dropped input tokens.");
        }

        if (Weak(first) || second != null && Weak(second))
        {
            return Abstain(input, "Low confidence or tied Laya choices.");
        }

        var label = second == null
            ? Labels[Joint.Options.IndexOf(first.Value)]
            : Compare(first.Value, second.Value);

        if (label == Label.Uncertain)
        {
            return Abstain(input, "Inconclusive Laya prediction.");
        }

        var evidence = RoslynClassifier.Support(input, label);

        if (label != Label.Clear && evidence.IsEmpty)
        {
            return Abstain(input, "No supporting bound operation for the Laya prediction.");
        }

        var scores = second == null
            ? Labels.Zip(first.Scores).ToImmutableDictionary(pair => pair.First, pair => pair.Second)
            : null;

        return new Prediction(input.CaseId, label, evidence, Scores: scores);
    }

    private bool Weak(Choice answer) =>
        answer.Confidence < _threshold || answer.Scores.Count(p => p == answer.Confidence) > 1;

    private static Label Compare(string name, string behavior) => (name, behavior) switch
    {
        (_, "unclear") => Label.Uncertain,
        ("read or check" or "minimum" or "maximum" or "first" or "last" or "sum" or "difference", "write or save")
            => Label.Write,
        ("minimum", "maximum") or ("maximum", "minimum") or
        ("first", "last") or ("last", "first") or
        ("sum", "difference") or ("difference", "sum") => Label.Contradiction,
        ("unclear", _) => Label.Vague,
        ("other specific task", _) => Label.Uncertain,
        _ when name == behavior => Label.Clear,
        _ => Label.Uncertain
    };

    private static string Signature(MethodInput input) =>
        $"{input.ResultType} {input.ContainingType}.{input.Name}({string.Join(", ", input.ParameterTypes)})";

    private string Operations(MethodInput input)
    {
        var facts = new List<string>();

        foreach (var fact in input.Operations)
        {
            var target = fact.IsSelf ? "[self]" : MaskIdentifier(fact.Target, input.Name);
            var receiver = MaskIdentifier(fact.Receiver, input.Name);
            var qualified = target.StartsWith(receiver + ".", StringComparison.Ordinal);
            var suffix = receiver.Length > 0 && !qualified ? $" on {receiver}" : "";
            facts.Add($"{fact.Kind} {target}{suffix}");
        }

        return facts.Count == 0 ? "No recorded operations" : string.Join(", ", facts);
    }

    private string MaskIdentifier(string value, string name)
    {
        if (!_independent || !value.Contains(name, StringComparison.Ordinal))
        {
            return value;
        }

        return Regex.Replace(value, $@"(?<!\w){Regex.Escape(name)}(?!\w)", "[self]");
    }

    private static Prediction Abstain(MethodInput input, string reason) =>
        new(input.CaseId, Label.Uncertain, [], reason);

    private static void ValidateThreshold(double threshold)
    {
        if (!double.IsFinite(threshold) || threshold is < 0 or > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(threshold));
        }
    }

    private sealed record Request(int Index, string Signature, string Operations)
    {
        public int Length => Signature.Length + 1 + Operations.Length;
    }
}
