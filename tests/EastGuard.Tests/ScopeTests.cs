using System.Text.Json;
using EastGuard.Analysis.Rules;
using EastGuard.Cli;
using EastGuard.Cli.Catalog;
using EastGuard.Cli.Runs;
using EastGuard.Cli.Scanning;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using ProjectInfo = EastGuard.Cli.Runs.ProjectInfo;

namespace EastGuard.Tests;

public sealed class ScopeTests
{
    [Theory]
    [InlineData("VAR-01", "int a = 1;", true)]
    [InlineData("VAR-01", "C a = new();", true)]
    [InlineData("VAR-01", "long a = 1;", false)]
    [InlineData("VAR-01", "const int a = 1;", false)]
    [InlineData("VAR-01", "int[] a = [1];", false)]
    [InlineData("MET-03", "int a = 1;", true)]
    [InlineData("MET-03", "int a = field;", false)]
    [InlineData("MET-03", "Run();", false)]
    public void Analyze_BoundLocalOrMethod_RespectsBinding(string rule, string body, bool expected)
    {
        var source = $"class C {{ int field; private void Run() {{ {body} }} }}";
        var id = RuleCatalog.Current.GetRule(rule).Checks.Single().Id;

        Assert.Equal(expected, Bound(source, "").Any(o => o.Id == id));
    }

    [Fact]
    public void Analyze_TaskForwarding_RebindsAnUnchangedCaller()
    {
        const string caller = "using System.Threading.Tasks; class C { Task Run() => Service.Get(); }";
        const string prefix = "using System.Threading.Tasks; class Service { public static ";
        var id = RuleCatalog.Current.GetRule("ASYNC-01").Checks.Single().Id;

        var forwarded = Bound(caller, prefix + "Task Get() => Task.CompletedTask; }");
        Assert.Contains(forwarded, o => o.Id == id);
        var generic = Bound(caller, prefix + "Task<int> Get() => Task.FromResult(1); }");
        Assert.DoesNotContain(generic, o => o.Id == id);
    }

    [Theory]
    [InlineData("UI-01", "<Card A='1'\n  B='2' />")]
    [InlineData("UI-05", "<input />")]
    [InlineData("FORM-03", "<InputText @bind-Value='a' ValueChanged='Change' />")]
    [InlineData("FORM-07", "<button type='submit' disabled='@(!valid)'>Save</button>")]
    [InlineData("BLZ-01", "@code {}")]
    [InlineData("BLZ-03", "@inject Service S\n@code { [Parameter] public int Id {get;set;} void OnInitializedAsync() {} }")]
    [InlineData("BLZ-06", "<div />")]
    public void Analyze_Component_ReportsReviewWithoutScanningComments(string rule, string source)
    {
        var run = Component("Item.razor", source);
        var clean = Component("ItemPage.razor", "@* " + source + " *@\n<input id='id' />");

        Assert.Contains(run.Findings, f => f.Rule == rule && f.RequiresReview);
        Assert.Empty(clean.Findings);
        Assert.Equal(7, Assert.Single(run.Files).Rules.Length);
    }

    [Fact]
    public void Analyze_DifferentPathAndIndentation_ReusesOnlySyntax()
    {
        var initial = Document("Other", "Other", "4", null);
        var changed = Document("Item", "Root", "2", initial);

        Assert.Contains(initial.Findings, f => f.Rule == "STR-08");
        Assert.Contains(initial.Findings, f => f.Rule == "STR-10");
        Assert.Contains(initial.Findings, f => f.Rule == "FMT-02");
        Assert.Equal(1, changed.CacheHits);
        Assert.DoesNotContain(changed.Findings, f => f.Rule is "STR-08" or "STR-10" or "FMT-02");
        Assert.DoesNotContain("VAR-01", Assert.Single(changed.Files).Rules);
    }

    [Fact]
    public void Analyze_ProjectSettings_ReviewsEachVariant()
    {
        var run = new AnalysisRun { Target = "App", Scope = "workspace" };
        var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary);
        ProjectReviews.Analyze(run, new ProjectInfo("App.csproj", "App", null, 1), options);
        var strict = options.WithNullableContextOptions(NullableContextOptions.Enable)
            .WithGeneralDiagnosticOption(ReportDiagnostic.Error);
        ProjectReviews.Analyze(run, new ProjectInfo("A.B.C.csproj", "A.B.C", null, 1), strict);

        Assert.Equal(2, run.ReviewedProjects);
        Assert.Equal(["ARK-01", "NULL-04"], run.Findings.Select(f => f.Rule));
        Assert.All(run.Findings, f => Assert.Equal("App", f.Project));
    }

    [Fact]
    public async Task ExecuteAsync_Checklist_SeparatesManualAndPendingIdsFromChecks()
    {
        using var output = new StringWriter();
        var exit = await Command.ExecuteAsync(["checklist", "--json"], output, null, CancellationToken.None);
        using var json = JsonDocument.Parse(output.ToString());
        var items = json.RootElement.EnumerateArray().ToArray();

        Assert.Equal(0, exit);
        Assert.Equal(100, items.Where(i => i.GetProperty("status").GetString() == "manual")
            .Sum(i => i.GetProperty("ids").GetArrayLength()));
        Assert.Equal(14, items.Where(i => i.GetProperty("status").GetString() == "pending")
            .Sum(i => i.GetProperty("ids").GetArrayLength()));

        foreach (var item in items)
        {
            var action = item.GetProperty("action").GetString();
            var missingAction = string.IsNullOrWhiteSpace(action);
            Assert.False(missingAction);
        }
    }

    [Fact]
    public void Analyze_AutomaticRuleWithLocalConflict_ReclassifiesCachedObservation()
    {
        const string source = "namespace Sample;\nclass Item {\n    int Id {get;}\n}";
        var tree = CSharpSyntaxTree.ParseText(source, path: "Item.cs");
        var first = new AnalysisRun { Target = "Item.cs", Scope = "syntax" };
        var second = new AnalysisRun { Target = "Item.cs", Scope = "syntax" };
        var style = new FileStyle(null, null, null);
        var input = new SourceInput(tree.GetCompilationUnitRoot(), null, style, null);
        new SourceScan(first, null).Analyze(input, CancellationToken.None);
        var changed = input with { Style = style with { OpenBrace = "none" } };
        new SourceScan(second, first).Analyze(changed, CancellationToken.None);

        Assert.Contains(first.Findings, f => f.Rule == "FMT-01" && !f.RequiresReview);
        Assert.Equal(1, second.CacheHits);
        Assert.Contains(second.Findings, f => f.Rule == "FMT-01" && f.RequiresReview && f.Conflict != null);
    }

    [Fact]
    public void Analyze_IncompleteSyntax_SkipsMalformedCandidate()
    {
        var root = CSharpSyntaxTree.ParseText("class C { void M() { var x = new C { A = 1, B = }; } }")
            .GetCompilationUnitRoot();
        var id = RuleCatalog.Current.GetRule("FMT-06").Checks.Single().Id;

        var observations = ReviewChecks.Analyze(root, CancellationToken.None);
        Assert.DoesNotContain(observations, o => o.Id == id);
        Assert.Throws<OperationCanceledException>(() => ReviewChecks.Analyze(root, new CancellationToken(true)));
    }

    private static IEnumerable<Observation> Bound(string source, string dependency)
    {
        var tree = CSharpSyntaxTree.ParseText(source);
        var compilation = CSharpCompilation.Create("Bound",
            [tree, CSharpSyntaxTree.ParseText(dependency)],
            [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        Assert.DoesNotContain(compilation.GetDiagnostics(), d => d.Severity == DiagnosticSeverity.Error);

        return SemanticChecks.Analyze(tree.GetCompilationUnitRoot(), compilation.GetSemanticModel(tree), CancellationToken.None);
    }

    private static AnalysisRun Component(string path, string source)
    {
        var run = new AnalysisRun { Target = path, Scope = "syntax" };
        ComponentScan.Analyze(run, path, SourceText.From(source), null, true, CancellationToken.None);

        return run;
    }

    private static AnalysisRun Document(string name, string rootNamespace, string size, AnalysisRun? previous)
    {
        var path = Path.GetFullPath(name + ".cs");
        var project = new ProjectInfo(Path.GetFullPath("App.csproj"), "App", null, 1);
        var tree = CSharpSyntaxTree.ParseText("namespace Root; class Item { void M()\n{\n  M();\n}\n}", path: path);
        var style = new FileStyle(null, null, null, "space", size);
        var input = new SourceInput(tree.GetCompilationUnitRoot(), project, style, null, rootNamespace);
        var run = new AnalysisRun { Target = path, Scope = "syntax" };
        new SourceScan(run, previous).Analyze(input, CancellationToken.None);

        return run;
    }
}
