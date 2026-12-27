using EastGuard.Analysis;
using EastGuard.Analysis.Rules;
using EastGuard.Cli.Runs;
using EastGuard.Cli.Scanning;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace EastGuard.Tests;

public sealed class NestedCallTests
{
    private static readonly MetadataReference[] References =
    [
        .. AnalyzerTests.References,
        MetadataReference.CreateFromFile(typeof(Assert).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(FakeItEasy.A).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(System.Linq.Expressions.Expression).Assembly.Location)
    ];

    [Theory]
    [InlineData("Use(TimeSpan.FromSeconds(10));")]
    [InlineData("Use(TimeSpan.FromMinutes(1.5));")]
    [InlineData("Use(TimeSpan.FromTicks(id));")]
    [InlineData("Use(TimeSpan.FromDays(1));")]
    [InlineData("Use(TimeSpan.FromHours(2));")]
    [InlineData("Use(TimeSpan.FromMilliseconds(10));")]
    [InlineData("Use(TimeSpan.FromMicroseconds(2));")]
    [InlineData("Use(DateTimeOffset.FromUnixTimeMilliseconds(1));")]
    [InlineData("Assert.Same(repo, Assert.IsAssignableFrom<C>(result));")]
    [InlineData("Use(id.ToString(key.ToString()));", "EG0341")]
    [InlineData("Assert.Equal(id, Assert.Single(items.Where(x => x > 0)));", "EG0341 EG0120")]
    [InlineData("Use(repo.Load(id).Extend());", "EG0341")]
    [InlineData("Use(DateOnly.FromDateTime(DateTime.Today));")]
    [InlineData("Use(TimeOnly.FromDateTime(date));")]
    [InlineData("Use(DateTimeOffset.FromUnixTimeSeconds(id));")]
    [InlineData("Use(id.ToString());")]
    [InlineData("Use(key.ToString());")]
    [InlineData("Assert.Equal(id, Assert.Single(items));")]
    [InlineData("Assert.Empty(Fake.GetCalls(repo));")]
    [InlineData("Assert.NotNull(Assert.IsType<C>(result));")]
    [InlineData("A.CallTo(() => repo.Save(A<int>.That.Matches(x => x == id)));")]
    [InlineData("A.CallTo(() => repo.Load(A<int>.That.Matches(x => x == id)));")]
    [InlineData("items.Where(x => x > 0).Select(x => x + 1).ToList();")]
    [InlineData("repo.Next().Next().Save(id);")]
    [InlineData("Use(repo.Id);")]
    [InlineData("Use(nameof(repo));")]
    [InlineData("Use(repo.Id.ToString());")]
    [InlineData("Use(repo.Computed.ToString());", "EG0120")]
    [InlineData("Use(repo.Load(id), id.ToString(), Math.Abs(id));", "EG0341 EG0120")]
    [InlineData("Use(repo.Load(id));", "EG0341")]
    [InlineData("Assert.Equal(id, Single(items));", "EG0341")]
    [InlineData("A.CallTo(() => repo.Save(Matches(id)));", "EG0341")]
    [InlineData("Use(TimeSpan.FromSeconds(seconds));", "EG0120")]
    [InlineData("Use(repo.Id.ToString(\"X\"));", "EG0120")]
    [InlineData("Assert.Empty(Fake.GetCalls(repo = this));", "EG0120")]
    [InlineData("Assert.Equal(id, Assert.Single(id == 1 ? items : items));", "EG0120")]
    [InlineData("A.CallTo(() => repo.Save(A<int>.That.Matches(x => repo.Load(repo.Load(x)) == id)));", "EG0341")]
    [InlineData("Use(Convert(id));", "EG0341")]
    [InlineData("Use(FromSeconds(id));", "EG0341")]
    [InlineData("Use(repo.ToString());", "EG0341")]
    [InlineData("Assert.True(repo.CanEdit());", "EG0341")]
    [InlineData("Assert.Empty(GetCalls(repo));", "EG0341")]
    [InlineData("Use(Generic<int>(id));", "EG0341")]
    [InlineData("Use(id.Extend());", "EG0341")]
    [InlineData("Use(repo.Load(\"a\"));", "EG0341")]
    [InlineData("Use((repo.Load(id)));", "EG0341")]
    [InlineData("Use(repo?.Load(id));", "EG0341")]
    [InlineData("Use(await Task.FromResult(id));", "EG0341")]
    [InlineData("Use(Task.FromResult(id));", "EG0341")]
    [InlineData("Use(await repo.LoadAsync());", "EG0341")]
    [InlineData("var c = new C(repo.Load(id));", "EG0341")]
    [InlineData("C c = new(repo.Load(id));", "EG0341")]
    [InlineData("Use(Math.Abs(repo.Load(id)));", "EG0341 EG0341")]
    [InlineData("Use(Math.Abs(Math.Abs(id)));", "EG0341 EG0120")]
    [InlineData("Use(TimeSpan.FromSeconds(repo.Load(id)));", "EG0341 EG0341")]
    [InlineData("Assert.Equal(id, Assert.Single(repo.Items()));", "EG0341 EG0341")]
    [InlineData("Use(Math.Abs(id));", "EG0120")]
    [InlineData("Use(int.Parse(\"1\"));", "EG0120")]
    [InlineData("Use(id.ToString(\"D\"));", "EG0120")]
    [InlineData("Use(result.ToString());", "EG0120")]
    [InlineData("Use(TimeSpan.FromSeconds(id, 1));", "EG0120")]
    [InlineData("Use(TimeSpan.FromSeconds(id++));", "EG0120")]
    [InlineData("Use(TimeSpan.FromSeconds(id = 1));", "EG0120")]
    [InlineData("Use(TimeSpan.FromSeconds(id > 0 ? 1 : 2));", "EG0120")]
    [InlineData("Use(TimeSpan.FromSeconds(await repo.LoadAsync()));", "EG0341 EG0341")]
    [InlineData("Use(repo.Load(id).ToString());", "EG0120")]
    [InlineData("Use(Assert.Single(items));", "EG0120")]
    [InlineData("Assert.Equal(id, Assert.Single(items, x => x > 0));", "EG0120")]
    [InlineData("Use(Fake.GetCalls(repo));", "EG0120")]
    [InlineData("repo.Save(A<int>.That.Matches(x => x == id));", "EG0120")]
    [InlineData("Other(() => repo.Save(A<int>.That.Matches(x => x == id)));", "EG0120")]
    [InlineData("A.CallTo(() => repo.Save(repo.Load(id)));", "EG0341")]
    [InlineData("Other(() => repo.Save(repo.Load(id)));", "EG0341")]
    [InlineData("Use(Missing());", "EG0120", false)]
    [InlineData("Use(repo.Load(id)", "EG0120", false)]
    [InlineData("Use(repo.Load(", "EG0120", false)]
    public async Task Analyze_ArgumentResults_BothHostsAgree(
        string statement,
        string expected = "",
        bool complete = true)
    {
        var source = $$"""
            using System;
            using System.Linq;
            using System.Threading.Tasks;
            using FakeItEasy;
            using Xunit;

            static class Extensions { public static int Extend(this int i) => i; }
            struct Seconds { public static implicit operator double(Seconds value) => 0; }
            class C(object value)
            {
                public int Id { get; }
                public int Computed => Load(1);
                void Use(object a, object b, object c) {}
                void Use(object x) {}
                void Other(Action a) {}
                public int Load(int i) => i;
                int Load(string s) => 0;
                public void Save(int i) {}
                int[] Items() => [];
                C Next() => this;
                Seconds seconds;
                int Single(int[] items) => 1;
                public int Matches(int id) => id;
                int FromSeconds(int i) => i;
                object[] GetCalls(C c) => [];
                int Convert(int i) => i;
                public override string ToString() => "";
                T Generic<T>(T i) => i;
                bool CanEdit() => true;
                Task<int> LoadAsync() => Task.FromResult(1);
                async Task Run(C repo, int[] items, object result, int id, Guid key, DateTime date)
                {
                    {{statement}}
                }
            }
            """;

        var compilation = Compile(source, "Sample", References);

        await VerifyBothHostsAsync(compilation, expected, complete);
    }

    [Theory]
    [InlineData("class Child : Parent { public Child() : base(Read()) {} }")]
    [InlineData("class Child() : Parent(Read()) {}")]
    [InlineData("class Child : Parent { Child() : this(Read()) {} Child(int i) : base(i) {} }")]
    public async Task Analyze_ConstructorInitializers_ReportProjectCalls(string child)
    {
        const string parent = "class Parent(int i) { protected static int Read() => 1; }";
        var compilation = Compile(parent + child, "Sample", References);

        await VerifyBothHostsAsync(compilation, "EG0341", true);
    }

    [Fact]
    public async Task Analyze_UnsignedImitationOfXunit_RequiresReview()
    {
        const string dependency = """
            namespace Xunit;
            public static class Assert
            {
                public static T Single<T>(System.Collections.Generic.IEnumerable<T> items) => default;
                public static void Equal<T>(T a, T b) {}
            }
            """;
        const string caller = "class C { void M(int[] xs) => Xunit.Assert.Equal(1, Xunit.Assert.Single(xs)); }";
        var library = Compile(dependency, "xunit.assert", AnalyzerTests.References);
        using var buffer = new MemoryStream();
        var result = library.Emit(buffer);
        Assert.True(result.Success);
        buffer.Position = 0;
        var external = MetadataReference.CreateFromStream(buffer);

        var compilation = Compile(caller, "Client", [.. AnalyzerTests.References, external]);

        await VerifyBothHostsAsync(compilation, "EG0120", true);
    }

    [Fact]
    public void Analyze_StandaloneFile_ReviewsUnboundResultsWithoutScoringThem()
    {
        const string source = "namespace Sample; class C { void M() => Use(Get(), nameof(C)); }";
        var tree = CSharpSyntaxTree.ParseText(source, path: "C.cs");
        var root = tree.GetCompilationUnitRoot();
        var style = new FileStyle(null, null, null);
        var input = new SourceInput(root, null, style, null);
        var run = new AnalysisRun { Target = tree.FilePath, Scope = "syntax" };
        var scan = new SourceScan(run, null);

        scan.Analyze(input, CancellationToken.None);

        var review = Assert.Single(run.Findings, f => f.Rule == "MET-04");
        Assert.Equal("EG0120", review.Id);
        Assert.Equal("review", review.Kind);
        var score = EastGuard.Cli.Readability.Calculate(run);
        Assert.Equal(0, score.Failed);
    }

    [Fact]
    public async Task Analyze_SameCallerWithProjectOrExternalReference_RebindsOwnership()
    {
        const string dependency = """
            public class Lib
            {
                public static int Read() => 1;
                public static int Id { get; }
            }
            """;
        const string caller = """
            class Client
            {
                void Run()
                {
                    System.Console.WriteLine(Lib.Read());
                    System.Console.WriteLine(Lib.Id.ToString());
                }
            }
            """;
        var library = Compile(dependency, "Library", References);
        var console = MetadataReference.CreateFromFile(typeof(Console).Assembly.Location);
        var project = library.ToMetadataReference();
        using var buffer = new MemoryStream();
        var result = library.Emit(buffer);
        Assert.True(result.Success);
        buffer.Position = 0;
        var external = MetadataReference.CreateFromStream(buffer);

        var compilation = Compile(caller, "Client", [.. References, console, project]);
        var replacement = compilation.ReplaceReference(project, external);

        await VerifyBothHostsAsync(compilation, "EG0341 EG0120", true);
        await VerifyBothHostsAsync(replacement, "EG0120 EG0120", true);
    }

    private static CSharpCompilation Compile(string source, string name, MetadataReference[] references)
    {
        var tree = CSharpSyntaxTree.ParseText(source, path: name + ".cs");
        var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary);

        return CSharpCompilation.Create(name, [tree], references, options);
    }

    private static async Task VerifyBothHostsAsync(CSharpCompilation compilation, string expected, bool complete)
    {
        if (complete)
        {
            var errors = compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error);
            Assert.Empty(errors);
        }

        var tree = compilation.SyntaxTrees.Single();
        var model = compilation.GetSemanticModel(tree);
        var root = tree.GetCompilationUnitRoot();
        var style = new FileStyle(null, null, null);
        var input = new SourceInput(root, null, style, model);
        var run = new AnalysisRun { Target = tree.FilePath, Scope = "workspace" };
        var scan = new SourceScan(run, null);

        scan.Analyze(input, CancellationToken.None);
        var driver = compilation.WithAnalyzers([new EastGuardAnalyzer()]);
        var diagnostics = await driver.GetAnalyzerDiagnosticsAsync();

        Assert.DoesNotContain(diagnostics, d => d.Id == "AD0001");
        var cli = run.Findings
            .Where(f => f.Rule == "MET-04")
            .ToArray();
        var analyzer = diagnostics
            .Where(d => d.Id is "EG0120" or "EG0341")
            .OrderBy(d => d.Location.SourceSpan.Start)
            .ToArray();
        var ids = cli.Select(f => f.Id);
        var actual = string.Join(" ", ids);
        var positions = cli.Select(f => (f.Line, f.Column));
        Assert.Equal(expected, actual);
        Assert.Distinct(positions);
        Assert.Equal(cli.Length, analyzer.Length);

        for (var index = 0; index < cli.Length; index++)
        {
            var finding = cli[index];
            var diagnostic = analyzer[index];
            var position = diagnostic.Location.GetLineSpan().StartLinePosition;
            Assert.Equal(finding.Id, diagnostic.Id);
            Assert.Equal(finding.Line, position.Line + 1);
            Assert.Equal(finding.Column, position.Character + 1);
            Assert.Equal(finding.Length, diagnostic.Location.SourceSpan.Length);
            Assert.Equal(finding.Id == "EG0120" ? "review" : "violation", finding.Kind);
            Assert.Equal(finding.Kind == "review" ? DiagnosticSeverity.Info : DiagnosticSeverity.Warning,
                diagnostic.Severity);
        }
    }
}
