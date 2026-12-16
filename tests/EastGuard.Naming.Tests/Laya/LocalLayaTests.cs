using System.Collections.Immutable;
using System.Diagnostics;
using EastGuard.Naming.Providers.Laya;
using Xunit.Abstractions;

namespace EastGuard.Naming.Tests.Laya;

public sealed class LocalLayaTests(ITestOutputHelper output)
{
    [LocalModel]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RepeatsHandBuiltBatchOnCpu(bool independent)
    {
        var opposite = LayaClassifierTests.Opposite;
        var matching = opposite with { CaseId = "id-02", Name = "GetMinimum" };
        var write = new MethodInput("id-03", "synthetic", "IsOrderValid", "Orders", ["Order"], "bool",
            [new Fact("direct", OperationKind.ParameterWrite, "Order.Status", "Order")]);
        var save = write with { CaseId = "id-04", Name = "ValidateAndSave" };
        ImmutableArray<MethodInput> inputs = [opposite, matching, write, save];
        var clock = Stopwatch.StartNew();
        var directory = Environment.GetEnvironmentVariable("EASTGUARD_TEST_LAYA")!;
        using var classifier = new LayaClassifier(directory, independent, threshold: 0.5);
        var initialization = clock.ElapsedMilliseconds;
        clock.Restart();
        var first = await ResponseCheck.RunAsync(classifier, inputs, default);
        var firstMs = clock.ElapsedMilliseconds;
        clock.Restart();
        var repeated = await ResponseCheck.RunAsync(classifier, inputs, default);
        var secondMs = clock.ElapsedMilliseconds;

        Assert.Equal(first.Select(p => p.Label), repeated.Select(p => p.Label));
        Assert.Equal(first.Select(p => p.Abstention), repeated.Select(p => p.Abstention));
        Assert.Contains(first, decision => decision.Label != Label.Uncertain);
        Assert.Equal(inputs.Length, classifier.LastRescored);
        Assert.All(classifier.LastTokenCounts, tokens => Assert.InRange(tokens, 1, 1024));
        output.WriteLine($"Initialization {initialization} ms, first {firstMs} ms, repeat {secondMs} ms.");
        output.WriteLine($"Tokens {string.Join(", ", classifier.LastTokenCounts)}.");
        output.WriteLine($"Predictions {string.Join(", ", first.Select(p => p.Label))}.");

        if (!independent)
        {
            var qualified = "Demo" + string.Concat(Enumerable.Repeat(".A", 1600));
            var excessive = opposite with { ContainingType = qualified };
            var decision = Assert.Single(await ResponseCheck.RunAsync(classifier, [excessive], default));

            Assert.Equal(Label.Uncertain, decision.Label);
            Assert.Contains("tokenizer dropped", decision.Abstention);
            Assert.Equal(1024, Assert.Single(classifier.LastTokenCounts));
        }
    }

    private sealed class LocalModelAttribute : TheoryAttribute
    {
        public LocalModelAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("EASTGUARD_TEST_LAYA")))
            {
                Skip = "Set EASTGUARD_TEST_LAYA to the prepared multilingual directory to run offline CPU tests.";
            }
        }
    }
}
