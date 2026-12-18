using System.Collections.Immutable;
using System.Reflection;
using EastGuard.Analysis.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace EastGuard.Tests;

public sealed class LinqCheckTests
{
    private static readonly IReadOnlyList<MetadataReference> References = CreateReferences();

    [Theory]
    [InlineData("data.Where(x => x > 0).ToList()", "ToList")]
    [InlineData("query.Where(x => x > 0).Count()", "Count")]
    [InlineData("query.Select(x => x).ToList()", "ToList")]
    [InlineData("data.Skip(1).Select<int, int>(x => x)", "Select")]
    [InlineData("data.Skip(1) /* 🎯 */ .Take(2)", "Take")]
    public void Analyze_SameLine_ReportsSecondIdentifier(string expression, string identifier)
    {
        var source = CreateSource(expression);
        var model = CreateModel(source);
        var root = model.SyntaxTree.GetCompilationUnitRoot();
        var start = source.LastIndexOf(identifier, StringComparison.Ordinal);

        var observations = LinqCheck.Analyze(root, model, CancellationToken.None);

        Assert.Equal(new Observation("EG0008", start, identifier.Length), Assert.Single(observations));
    }

    [Fact]
    public void Analyze_ThreeSteps_ReportsEachLaterMethodOnceInSourceOrder()
    {
        var source = CreateSource("data.Where(x => x > 0).Select(x => x + 1).ToList()");
        var model = CreateModel(source);
        var root = model.SyntaxTree.GetCompilationUnitRoot();

        var observations = LinqCheck.Analyze(root, model, CancellationToken.None);

        var names = observations.Select(o => source.Substring(o.Start, o.Length));
        Assert.Equal(new[] { "Select", "ToList" }, names);
    }

    [Theory]
    [InlineData("data.ToList()")]
    [InlineData("data.Where(x => x > 0)\n.ToList()")]
    [InlineData("query.Where(x => x > 0)\r\n.Count()")]
    [InlineData("data.Where(\nx => x > 0).ToList()")]
    [InlineData("Enumerable.Where(data, x => x > 0).ToList()")]
    [InlineData("data.Skip(data.Count())\n.Take(3)\n.ToList()")]
    public void Analyze_NoAdjacentExtensionsOnSameLine_SkipsExpression(string expression)
    {
        var source = CreateSource(expression);
        var model = CreateModel(source);
        var root = model.SyntaxTree.GetCompilationUnitRoot();

        var observations = LinqCheck.Analyze(root, model, CancellationToken.None);

        Assert.Empty(observations);
    }

    [Theory]
    [InlineData("data.Transform().ToList()")]
    [InlineData("data.Where(x => x > 0).Transform()")]
    public void Analyze_OneCustomExtension_IgnoresPair(string expression)
    {
        var source = $$"""
            using System.Collections.Generic;
            using System.Linq;

            public static class Custom
            {
                public static IEnumerable<int> Transform(this IEnumerable<int> data) => data;
                public static object Run(int[] data) => {{expression}};
            }
            """;
        var model = CreateModel(source);
        var root = model.SyntaxTree.GetCompilationUnitRoot();

        var observations = LinqCheck.Analyze(root, model, CancellationToken.None);

        Assert.Empty(observations);
    }

    [Theory]
    [InlineData("System.Linq", "Enumerable")]
    [InlineData("System.Linq", "Queryable")]
    [InlineData("Example", "Enumerable")]
    public void Analyze_OwnTypeWithSimilarNames_IgnoresChain(string typeNamespace, string typeName)
    {
        var source = $$"""
            namespace {{typeNamespace}};

            public static class {{typeName}}
            {
                public static int Where(this int value) => value;
                public static int Select(this int value) => value;
                public static int Run(int n) => n.Where().Select();
            }
            """;
        var model = CreateModel(source);
        var root = model.SyntaxTree.GetCompilationUnitRoot();

        var observations = LinqCheck.Analyze(root, model, CancellationToken.None);

        Assert.Empty(observations);
    }

    [Theory]
    [InlineData("data.Where(x => x > 0).ToList()", "ToList")]
    [InlineData("query.Where(x => x > 0).Count()", "Count")]
    public void Analyze_NetStandard20References_ReportsChain(string expression, string identifier)
    {
        var source = CreateSource(expression);
        var tree = CSharpSyntaxTree.ParseText(source);
        var compilation = CSharpCompilation.Create(
            "Example",
            [tree],
            [MetadataReference.CreateFromFile(Path.Combine(AppContext.BaseDirectory, "netstandard-reference.dll"))],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        Assert.DoesNotContain(compilation.GetDiagnostics(), d => d.Severity == DiagnosticSeverity.Error);

        var observations = LinqCheck.Analyze(
            tree.GetCompilationUnitRoot(), compilation.GetSemanticModel(tree), CancellationToken.None);
        var observation = Assert.Single(observations);

        Assert.Equal(new Observation("EG0008", source.LastIndexOf(identifier, StringComparison.Ordinal), identifier.Length), observation);
    }

    [Theory]
    [InlineData("System.Core", "System.Core", "Enumerable", true)]
    [InlineData("System.Core", "System.Core", "Queryable", true)]
    [InlineData("netstandard", "netstandard", "Enumerable", true)]
    [InlineData("netstandard", "netstandard", "Queryable", true)]
    [InlineData("System.Linq", "System.Linq", "Enumerable", true)]
    [InlineData("System.Linq.Queryable", "System.Linq", "Queryable", true)]
    [InlineData("System.Core", "System.Linq", "Enumerable", false)]
    [InlineData("System.Linq", "System.Core", "Enumerable", false)]
    [InlineData("System.Linq", "System.Linq", "Queryable", false)]
    [InlineData("Lookalike", "System.Core", "Enumerable", false)]
    public void Analyze_ReferencedLinqType_RequiresTrustedTargetIdentity(
        string assemblyName, string keyAssemblyName, string typeName, bool expected)
    {
        var runtime = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        var key = AssemblyName.GetAssemblyName(Path.Combine(runtime, keyAssemblyName + ".dll")).GetPublicKey()!;
        var references = new[]
        {
            MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
            MetadataReference.CreateFromFile(Path.Combine(runtime, "System.Runtime.dll"))
        };
        var frameworkSource = $$"""
            namespace System.Linq;
            public static class {{typeName}}
            {
                public static int Where(this int value) => value;
                public static int Select(this int value) => value;
            }
            """;
        var framework = CSharpCompilation.Create(
            assemblyName,
            [CSharpSyntaxTree.ParseText(frameworkSource)],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
                .WithCryptoPublicKey(ImmutableArray.CreateRange(key))
                .WithPublicSign(true));
        using var image = new MemoryStream();
        var result = framework.Emit(image);
        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));

        const string source = "using System.Linq; class C { int Run(int n) => n.Where().Select(); }";
        var tree = CSharpSyntaxTree.ParseText(source);
        var frameworkBytes = image.ToArray();
        var reference = MetadataReference.CreateFromImage(frameworkBytes);
        var allReferences = references.Append(reference);
        var compilation = CSharpCompilation.Create(
            "Example",
            [tree],
            allReferences,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        Assert.DoesNotContain(compilation.GetDiagnostics(), d => d.Severity == DiagnosticSeverity.Error);

        var observations = LinqCheck.Analyze(tree.GetCompilationUnitRoot(), compilation.GetSemanticModel(tree), CancellationToken.None);

        if (expected)
        {
            var observation = Assert.Single(observations);
            Assert.Equal("EG0008", observation.Id);
            Assert.Equal("Select", source.Substring(observation.Start, observation.Length));
        }
        else
        {
            Assert.Empty(observations);
        }
    }

    [Theory]
    [InlineData("data.Where(x => x > 0).Missing()")]
    [InlineData("data.Where(x => x > 0).ToList(")]
    public void Analyze_BrokenChain_DoesNotGuessBinding(string expression)
    {
        var source = CreateSource(expression);
        var model = CreateModel(source, expectErrors: true);
        var root = model.SyntaxTree.GetCompilationUnitRoot();

        var observations = LinqCheck.Analyze(root, model, CancellationToken.None);

        Assert.Empty(observations);
    }

    private static string CreateSource(string expression)
    {
        return $$"""
            using System.Linq;

            public class Example
            {
                public object Run(int[] data, IQueryable<int> query) => {{expression}};
            }
            """;
    }

    private static SemanticModel CreateModel(string source, bool expectErrors = false)
    {
        var tree = CSharpSyntaxTree.ParseText(source);
        var compilation = CSharpCompilation.Create(
            "Example",
            [tree],
            References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var errors = compilation
            .GetDiagnostics()
            .Where(d => d.Severity == DiagnosticSeverity.Error);

        if (expectErrors)
        {
            Assert.NotEmpty(errors);
        }
        else
        {
            Assert.Empty(errors);
        }

        return compilation.GetSemanticModel(tree);
    }

    private static IReadOnlyList<MetadataReference> CreateReferences()
    {
        var runtime = Path.GetDirectoryName(typeof(object).Assembly.Location)
            ?? throw new InvalidOperationException("Cannot locate the .NET directory for the test compilation.");

        return
        [
            MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
            MetadataReference.CreateFromFile(Path.Combine(runtime, "System.Runtime.dll")),
            MetadataReference.CreateFromFile(Path.Combine(runtime, "System.Collections.dll")),
            MetadataReference.CreateFromFile(typeof(Enumerable).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(Queryable).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(System.Linq.Expressions.Expression).Assembly.Location)
        ];
    }
}
