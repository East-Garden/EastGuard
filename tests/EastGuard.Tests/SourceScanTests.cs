using EastGuard.Analysis.Rules;
using EastGuard.Cli.Runs;
using EastGuard.Cli.Scanning;
using Microsoft.CodeAnalysis.CSharp;

namespace EastGuard.Tests;

public sealed class SourceScanTests
{
    [Fact]
    public void Analyze_SameParseSettingsInDifferentOrder_ReusesSyntax()
    {
        var first = Parse(["FIRST", "SECOND"], ["alpha", "beta"], null);

        var second = Parse(["SECOND", "FIRST"], ["beta", "alpha"], first);

        Assert.Equal(1, second.CacheHits);
        Assert.Equal(first.Findings, second.Findings);
    }

    [Fact]
    public void Analyze_ChangedPreprocessorSymbols_RefreshesActiveCode()
    {
        var first = Parse(["FIRST"], [], null);

        var changed = Parse(["SECOND"], [], first);

        Assert.Single(first.Findings);
        Assert.Equal(0, changed.CacheHits);
        Assert.Empty(changed.Findings);
    }

    [Fact]
    public void Analyze_ChangedFeature_DoesNotReuseSyntax()
    {
        var first = Parse([], ["one"], null);

        var changed = Parse([], ["two"], first);

        Assert.Equal(0, changed.CacheHits);
    }

    private static AnalysisRun Parse(string[] symbols, string[] features, AnalysisRun? previous)
    {
        const string source = """
            #if FIRST
            class Sample { }
            #endif
            """;
        var entries = features.Select(f => KeyValuePair.Create(f, "enabled"));
        var options = new CSharpParseOptions(preprocessorSymbols: symbols).WithFeatures(entries);
        var tree = CSharpSyntaxTree.ParseText(source, options, path: "Sample.cs");
        var root = tree.GetCompilationUnitRoot();
        var run = new AnalysisRun { Target = tree.FilePath, Scope = "syntax" };
        var scan = new SourceScan(run, previous);
        var style = new FileStyle(null, null, null);
        scan.Analyze(new SourceInput(root, null, style, null), CancellationToken.None);

        return run;
    }
}
