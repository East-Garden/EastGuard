using System.Collections.Immutable;
using EastGuard.Naming.Providers.Laya;

namespace EastGuard.Naming.Tests.Laya;

public sealed class LayaClassifierTests
{
    internal static readonly MethodInput Opposite = new("id-01", "synthetic", "GetMaximum", "Selection", ["int", "int"],
        "int", [new Fact("direct", OperationKind.Return, "System.Math.Min", "System.Math")]);

    [Fact]
    public async Task ScoresJointQuestionAndResolvesEvidenceFromFacts()
    {
        var fake = new FakeSession("returns the opposite");
        using var classifier = new LayaClassifier(fake, independent: false, threshold: 0.5);
        var decision = Assert.Single(await ResponseCheck.RunAsync(classifier, [Opposite], default));

        Assert.Equal(Label.Contradiction, decision.Label);
        Assert.Contains("direct", decision.EvidenceIds);
        Assert.Equal(1, decision.Scores![Label.Contradiction]);
        var state = Assert.Single(fake.States);
        Assert.Contains("GetMaximum", state);
        Assert.Contains("System.Math.Min", state);
        Assert.DoesNotContain("direct", state);
        Assert.DoesNotContain("id-01", state);
        Assert.DoesNotContain("synthetic", state);
    }

    [Fact]
    public async Task SeparatesIntentQuestionsAndMasksSelfReferences()
    {
        var self = new Fact("nested", OperationKind.Call, "Selection.GetMaximum", "Selection", IsSelf: true);
        var input = Opposite with { Operations = Opposite.Operations.Add(self) };
        var fake = new FakeSession("maximum", "minimum");
        using var classifier = new LayaClassifier(fake, independent: true, threshold: 0.5);
        var decision = Assert.Single(await ResponseCheck.RunAsync(classifier, [input], default));

        Assert.Equal(Label.Contradiction, decision.Label);
        Assert.Null(decision.Scores);
        Assert.Equal("int Selection.GetMaximum(int, int)", fake.States[0]);
        Assert.Contains("System.Math.Min", fake.States[1]);
        Assert.Contains("[self]", fake.States[1]);
        Assert.DoesNotContain("GetMaximum", fake.States[1]);
        Assert.Equal(1, classifier.LastRescored);
        Assert.Equal(2, classifier.LastTokenCounts.Length);
    }

    [Fact]
    public async Task MasksOnlyWholeIdentifiersInIndependentOperations()
    {
        var call = new Fact("direct", OperationKind.Call, "Profiles.GetProfile", "Profiles");
        var sameName = new Fact("other", OperationKind.Call, "Archive.Get", "Archive");
        var input = Opposite with { Name = "Get", Operations = [call, sameName] };
        var separate = new FakeSession("read or check", "read or check");
        var joint = new FakeSession("clear match");
        using var first = new LayaClassifier(separate, true, 0.5);
        using var second = new LayaClassifier(joint, false, 0.5);
        await first.ClassifyAsync([input], default);
        await second.ClassifyAsync([input], default);

        Assert.Contains("Profiles.GetProfile", separate.States[1]);
        Assert.DoesNotContain("Archive.Get", separate.States[1]);
        Assert.Contains("Archive.Get", joint.States[0]);
    }

    [Fact]
    public async Task RecognizesSupportedHiddenWritesAndVagueNames()
    {
        var fake = new FakeSession("read or check", "write or save", "unclear", "other specific task");
        using var classifier = new LayaClassifier(fake, true, 0.5);
        var write = new Fact("w", OperationKind.ParameterWrite, "Order.Status", "Order");
        var calculate = new Fact("c", OperationKind.Call, "Invoice.CalculateTax", "Invoice");
        var predicate = Opposite with { Name = "IsValid", Operations = [write] };
        var vague = Opposite with { Name = "ProcessData", Operations = [calculate] };
        var first = Assert.Single(await ResponseCheck.RunAsync(classifier, [predicate], default));
        var second = Assert.Single(await ResponseCheck.RunAsync(classifier, [vague], default));

        Assert.Equal(Label.Write, first.Label);
        Assert.Equal("w", Assert.Single(first.EvidenceIds));
        Assert.Equal(Label.Vague, second.Label);
        Assert.Equal("c", Assert.Single(second.EvidenceIds));
    }

    [Fact]
    public async Task UnsupportedWritesAndUnrelatedIntentsAbstain()
    {
        using var write = new LayaClassifier(new FakeSession("query hides a write"), false, 0.5);
        using var pair = new LayaClassifier(new FakeSession("minimum", "sum"), true, 0.5);

        foreach (var classifier in new[] { write, pair })
        {
            var result = Assert.Single(await ResponseCheck.RunAsync(classifier, [Opposite], default));

            Assert.Equal(Label.Uncertain, result.Label);
            Assert.Empty(result.EvidenceIds);
        }
    }

    [Fact]
    public async Task AbstainsOnWeakTiedAndTruncatedAnswers()
    {
        var weak = new Choice("clear match", 0.4, 8, false, [0.4, 0.2, 0.2, 0.1, 0.1]);
        var tie = new Choice("clear match", 0.5, 8, false, [0.5, 0.5, 0, 0, 0]);
        var dropped = new Choice("clear match", 1, 1024, true, [1, 0, 0, 0, 0]);

        foreach (var output in new[] { weak, tie, dropped })
        {
            using var classifier = new LayaClassifier(new FakeSession { Output = output }, false, 0.5);
            var result = Assert.Single(await ResponseCheck.RunAsync(classifier, [Opposite], default));

            Assert.Equal(Label.Uncertain, result.Label);
            Assert.NotNull(result.Abstention);
        }
    }

    [Fact]
    public async Task RejectsInconsistentAnswers()
    {
        var invalid = new Choice("clear match", 1, 20, false, [0, 0, 1, 0, 0]);
        using var classifier = new LayaClassifier(new FakeSession { Output = invalid }, false, 0.5);

        await Assert.ThrowsAsync<InvalidDataException>(() => classifier.ClassifyAsync([Opposite], default));
    }

    [Fact]
    public async Task ExcludesOversizedAndIncompleteRequestsBeforeInference()
    {
        var fake = new FakeSession();
        using var classifier = new LayaClassifier(fake, false, 0.5);
        var large = Opposite with { CaseId = "large", Name = new string('A', 5000) };
        var truncated = Opposite with { Truncated = true };
        var results = await ResponseCheck.RunAsync(classifier, [large, truncated], default);

        Assert.All(results, result => Assert.Equal(Label.Uncertain, result.Label));
        Assert.Empty(fake.States);
        Assert.Equal(0, classifier.LastRescored);
    }

    [Fact]
    public async Task ReusesSessionAndRestoresOriginalOrderAcrossBatches()
    {
        var fake = new FakeSession("clear match", "returns the opposite", "clear match", "returns the opposite");
        var inputs = Enumerable.Range(0, LayaClassifier.BatchSize + 1)
            .Select(i => Opposite with { CaseId = i.ToString(), ContainingType = new string('A', 20 - i) })
            .ToImmutableArray();

        using (var classifier = new LayaClassifier(fake, false, 0.5))
        {
            for (var i = 0; i < 2; i++)
            {
                var results = await classifier.ClassifyAsync(inputs, default);

                Assert.Equal(inputs.Select(input => input.CaseId), results.Select(result => result.CaseId));
                Assert.Equal(Label.Contradiction, results[0].Label);
                Assert.Equal(Label.Clear, results[1].Label);
                Assert.Equal(inputs.Length, classifier.LastRescored);
                Assert.False(fake.Disposed);
            }
        }

        Assert.True(fake.Disposed);
    }

    [Fact]
    public async Task CancellingDuringFirstIntentStopsBeforeSecond()
    {
        using var cancellation = new CancellationTokenSource();
        var fake = new FakeSession("minimum") { Cancel = cancellation };
        using var classifier = new LayaClassifier(fake, true, 0.5);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            classifier.ClassifyAsync([Opposite], cancellation.Token));
        Assert.Single(fake.States);
        Assert.Empty(classifier.LastTokenCounts);
    }

    private sealed class FakeSession(params string[] labels) : ILayaSession
    {
        private readonly Queue<string> _next = new(labels);

        public Choice? Output { get; init; }
        public CancellationTokenSource? Cancel { get; init; }
        public List<string> States { get; } = [];
        public bool Disposed { get; private set; }

        public ImmutableArray<Choice> Predict(Prompt prompt, string[] states)
        {
            States.AddRange(states);
            Cancel?.Cancel();
            var value = Output?.Value ?? _next.Dequeue();
            var scores = prompt.Options.Select(p => p == value ? 1d : 0);
            var decision = Output ?? new Choice(value, 1, 8, false, [.. scores]);

            return [.. Enumerable.Repeat(decision, states.Length)];
        }

        public void Dispose() => Disposed = true;
    }
}
