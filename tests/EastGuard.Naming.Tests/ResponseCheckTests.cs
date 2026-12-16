using System.Collections.Immutable;

namespace EastGuard.Naming.Tests;

public sealed class ResponseCheckTests
{
    private static readonly MethodInput Input = new("a", "smoke", "GetMaximum", "Example", ["int", "int"],
        "int", [new Fact("r", OperationKind.Return, "System.Math.Min", "System.Math")]);
    private static readonly Prediction Valid = new("a", Label.Contradiction, ["r"]);

    [Fact]
    public async Task ReordersResponsesByCase()
    {
        var classifier = new Fake([Valid with { CaseId = "b" }, Valid]);
        var results = await ResponseCheck.RunAsync(classifier, [Input, Input with { CaseId = "b" }], default);

        Assert.Equal(Valid, results[0]);
    }

    [Fact]
    public async Task RejectsMissingDuplicateUnknownAndUnsupportedResults()
    {
        await RejectAsync([]);
        await RejectAsync([Valid, Valid]);
        await RejectAsync([Valid with { CaseId = "x" }]);
        await RejectAsync([Valid with { Label = (Label)99 }]);
        await RejectAsync([Valid with { EvidenceIds = ["invented"] }]);
        await RejectAsync([Valid with { EvidenceIds = [] }]);
        await RejectAsync([Valid with { Label = Label.Uncertain }]);
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            ResponseCheck.RunAsync(new Fake([Valid, Valid]), [Input, Input with { CaseId = "b" }], default));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(-0.2)]
    [InlineData(1.1)]
    public async Task RejectsInvalidScores(double score)
    {
        await RejectAsync([Valid with { Scores = ImmutableDictionary<Label, double>.Empty.Add(Label.Clear, score) }]);
    }

    private static Task RejectAsync(ImmutableArray<Prediction> results) =>
        Assert.ThrowsAsync<InvalidDataException>(() => ResponseCheck.RunAsync(new Fake(results), [Input], default));

    private sealed class Fake(ImmutableArray<Prediction> results) : IClassifier
    {
        public Task<ImmutableArray<Prediction>> ClassifyAsync(ImmutableArray<MethodInput> inputs, CancellationToken token)
            => Task.FromResult(results);
    }
}
