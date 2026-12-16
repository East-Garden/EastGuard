using System.Collections.Immutable;
#if LAYA_SDK
using global::Laya;
using Microsoft.ML.OnnxRuntime;
#endif

namespace EastGuard.Naming.Providers.Laya;

internal sealed record Prompt(string Question, ImmutableArray<string> Options);

internal sealed record Choice(
    string Value,
    double Confidence,
    int Tokens,
    bool Truncated,
    ImmutableArray<double> Scores);

internal interface ILayaSession : IDisposable
{
    ImmutableArray<Choice> Predict(Prompt prompt, string[] states);
}

#if LAYA_SDK
internal sealed class LayaSession : ILayaSession
{
    private readonly LayaEngine _engine;

    public LayaSession(string directory)
    {
        try
        {
            OrtEnv.Instance().DisableTelemetryEvents();
            _engine = LayaEngine.Create(new LayaOptions
            {
                ModelDirectory = Path.GetFullPath(directory),
                Checkpoint = LayaCheckpoint.Multilingual,
                ExecutionProvider = LayaExecutionProvider.Cpu,
                IntraOpThreads = LayaClassifier.Threads,
                InterOpThreads = 1,
                AllowDownload = false,
                HuggingFaceToken = ""
            });
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw new InvalidDataException("Cannot initialize the Laya CPU session. Check the export and native SDK.");
        }

        try
        {
            LayaFiles.VerifyCaches(directory);

            if (_engine.Config is not { Encoder: "jhu-clsp/mmBERT-base", MaxLen: 1024, HeadMaxLen: 256 })
            {
                throw new InvalidDataException("Expected Laya multilingual with the original token limits.");
            }
        }
        catch
        {
            _engine.Dispose();

            throw;
        }
    }

    public ImmutableArray<Choice> Predict(Prompt prompt, string[] states)
    {
        var questions = new QuestionSet
        {
            ["decision"] = Question.Choice(prompt.Question, prompt.Options.ToArray())
        };

        try
        {
            var results = _engine.PredictBatch(states, questions, new LayaBatchOptions
            {
                BatchSize = LayaClassifier.BatchSize
            });

            return [.. results.Select(r => Read(r, prompt))];
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Native and SDK exceptions may contain the supplied state or model paths.
            throw new InvalidDataException("Laya CPU prediction failed. Check model and tokenizer compatibility.");
        }
    }

    public void Dispose() => _engine.Dispose();

    private static Choice Read(LayaResult result, Prompt prompt)
    {
        var usage = result.Usage;
        var answer = result["decision"].AsChoice();

        if (usage.Truncated == null || usage.StateTokensDropped == null || usage.Options?.Count > 0 ||
            !answer.Probabilities.Select(p => p.Key).SequenceEqual(prompt.Options))
        {
            throw new InvalidDataException("Missing Laya diagnostics or collapsed choices.");
        }

        return new Choice(answer.Choice, answer.AnswerConfidence, usage.InputTokens,
            usage.Truncated != 0 || usage.StateTokensDropped > 0, [.. answer.Probabilities.Select(p => p.Value)]);
    }
}
#endif
