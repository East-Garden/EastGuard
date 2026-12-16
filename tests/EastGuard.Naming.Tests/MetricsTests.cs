using System.Collections.Immutable;
using EastGuard.Naming.Roslyn;

namespace EastGuard.Naming.Tests;

public sealed class MetricsTests
{
    [Fact]
    public void FilteredAndAbstainedPositivesCountAsMissesButAmbiguityIsSeparate()
    {
        var item = new Outcome("a", Label.Write, [], false, Label.Uncertain, false, Label.Write,
            false, true, false, true, null);
        var metrics = Metrics.Calculate([
            item,
            item with { Id = "b", Candidate = false, Predicted = null },
            item with { Id = "c", Ambiguous = true, Expected = Label.Uncertain },
            item with { Id = "d", Expected = Label.Clear, Predicted = Label.Clear, Roslyn = Label.Clear }
        ], binary: false);

        var write = metrics.Results["EXP-NAM-002"];
        Assert.Equal(1, metrics.Abstained);
        Assert.Equal(1, metrics.Ambiguous);
        Assert.Equal(1, metrics.CandidateMisses);
        Assert.Equal(2, write.Fn);
        Assert.Equal(2, write.LostTrue);
        Assert.Null(write.Precision);
        Assert.Equal(0, write.Recall!.Rate);
        Assert.Null(metrics.Results["EXP-NAM-001"].Recall);
        Assert.Equal(1d / 3, write.Accuracy!.Rate);
    }

    [Fact]
    public void CalibrationFitsLowCosinesWithoutInventingRuleLabels()
    {
        var review = new Outcome("a", Label.Vague, [], false, null, false, null, false, true, false, true, 0.1);
        var cases = new[] { review, review with { Id = "b", Expected = Label.Clear, Cosine = 0.2 } };
        var cutoff = Metrics.Calibrate(cases);
        var decisions = cases.Select(item => item with { Flagged = item.Cosine <= cutoff }).ToArray();
        var result = Assert.Single(Metrics.Calculate(decisions, binary: true).Results);

        Assert.Equal(0.1, cutoff);
        Assert.Equal("overall", result.Key);
        Assert.Equal(1, result.Value.Tp);
        Assert.Equal(1, result.Value.Tn);
    }

    [Fact]
    public async Task RequiredNullableLookupAndConcealedWriteAreDifferentQuestions()
    {
        const string source = """
            namespace Example;
            public class ItemRepository
            {
                private string? _current;
                public string? GetCurrent() => _current; public string? FindCurrent() => _current;
                public string? GetAndCheck() { _current = null; return _current; }
                public string GetRequired() => _current ?? throw new System.InvalidOperationException();
            }
            """;
        var directory = Directory.CreateTempSubdirectory("naming-lookup-");
        var project = Path.Combine(directory.FullName, "Demo.csproj");
        File.WriteAllText(Path.Combine(directory.FullName, "Example.cs"), source);
        var demo = new Suite(project, new() { ["Example.cs"] = source }, [], "");
        var scan = new Workspace(project, "smoke", demo);
        try
        {
            await scan.LoadAsync(false, default, compilerOnly: true);
        }
        finally
        {
            directory.Delete(recursive: true);
        }

        var questions = scan.Methods
            .Where(scan.HasLookupReview)
            .Select(m => RoslynClassifier.Predict(m.Input).Label);

        Assert.Equal([Label.Clear, Label.Write], questions);
        Assert.Equal(4, scan.Methods.Count);
    }

    [Fact]
    public void RejectsUnrelatedEvidenceEvenIfIdExists()
    {
        var input = new MethodInput("a", "smoke", "GetMaximum", "Example", [], "int",
            [new Fact("r", OperationKind.Return, "System.Math.Max", "System.Math")]);
        var location = new Position(0, 1, 1, 1);
        var method = new LocalMethod("Demo.csproj", "net10.0", "Demo.cs", "Example.GetMaximum()", location,
            ImmutableDictionary<string, Position>.Empty.Add("r", location), input);

        Assert.Throws<InvalidDataException>(() =>
            Explanations.Resolve(method, new Prediction("a", Label.Contradiction, ["r"])));
    }
}
