using System.Collections.Immutable;
using System.Text.Json;
using EastGuard.Naming.Roslyn;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace EastGuard.Naming.Tests.Roslyn;

public sealed class MethodClassifierTests
{
    private static readonly CSharpCompilationOptions Settings = new(OutputKind.DynamicallyLinkedLibrary);
    private static readonly ImmutableArray<MetadataReference> References =
    [
        MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(Enumerable).Assembly.Location),
        MetadataReference.CreateFromFile(Path.Combine(Path.GetDirectoryName(typeof(object).Assembly.Location)!,
            "System.Runtime.dll"))
    ];

    [Theory]
    [InlineData("int GetMaximum(int a, int b) => Math.Min(a, b);", true)]
    [InlineData("int GetMaximum(int a, int b) => Math.Max(a, b);", false)]
    [InlineData("int GetMaximum(int a, int b) => Math.Max(a, Math.Min(a, b));", false)]
    [InlineData("int GetMaximum(int a, int b) { if (Math.Min(a, b) > 0) return a; return Math.Max(a, b); }", false)]
    [InlineData("int GetMinimum(int[] values) => values.Max();", true)]
    [InlineData("int GetMinimum(int[] values) => values.Min();", false)]
    [InlineData("int GetFirst(int[] values) => values.Last();", true)]
    [InlineData("int GetFirst(int[] values) => values.First();", false)]
    [InlineData("int GetMaximum(int x) { if (x > 0) return Math.Min(x, 2); return Math.Max(x, 1); }", false)]
    [InlineData("Task<int> GetMaximumAsync(int x) => Task.FromResult(Math.Min(x, 2));", true)]
    [InlineData("int GetMaximum(int x) { if (false) return Math.Min(x, 2); return Math.Max(x, 1); }", false)]
    [InlineData("int GetMaximum(int x) { int Max() => Math.Min(x, 2); return Math.Max(x, 2); }", false)]
    [InlineData("int GetMaximum(int x) => Math.Min(x, 2); class Math { public static int Min(int x, int b) => x; }", false)]
    public void ContradictionsDependOnTheDirectResult(string member, bool contradiction)
    {
        var input = Sample(member);
        var decision = RoslynClassifier.Predict(input);

        Assert.Equal(contradiction, decision.Label == Label.Contradiction);

        if (contradiction)
        {
            Assert.Equal(OperationKind.Return, input.Operations.Single(f => f.Id == decision.EvidenceIds[0]).Kind);
            Assert.True(RoslynClassifier.IsCandidate(input));
        }
    }

    [Theory]
    [InlineData("bool IsOrderValid(Order order) { order.Status = 1; return true; }", true)]
    [InlineData("bool IsOrderValid(Order order) { if (false) order.Status = 1; return true; }", false)]
    [InlineData("bool IsOrderValid(Order order) { Action set = () => order.Status = 1; return true; }", false)]
    [InlineData("bool IsOrderValid(Order order) { void Set() { order.Status++; } return true; }", false)]
    [InlineData("bool IsOrderValid(Order order) { order = new Order(); return true; }", false)]
    [InlineData("bool IsOrderValid() { var order = new Order { Status = 1 }; order.Status++; return true; }", false)]
    [InlineData("bool IsOrderValid(Order order) { Log(order.Status); return true; }", false)]
    [InlineData("bool IsOrderValid(Order order) { _cache = order.Status; return true; }", false)]
    [InlineData("bool ValidateAndSaveAsync(Order order) { order.Status = 1; return true; }", false)]
    [InlineData("bool IsValidAndSave(Order order) { order.Status = 1; return true; }", false)]
    [InlineData("bool CanRun() { Status++; return true; }", true)]
    [InlineData("bool CanRun() { int Status = 0; Status++; return true; }", false)]
    [InlineData("bool CanRun() { int Status = 0; this.Status += 1; return true; }", true)]
    [InlineData("bool IsReady() { Ready = true; return Ready; }", true)]
    [InlineData("bool TryGetCount(out int n) { n = 1; return true; }", false)]
    [InlineData("bool IsValid(ref int n) { n = 1; return true; }", true)]
    [InlineData("bool IsValid(IOrderRepository repo) { repo.UpdateAsync(); return true; }", false)]
    public void QueryRequiresExternalAssignment(string member, bool write)
    {
        var input = Sample(member);
        var decision = RoslynClassifier.Predict(input);

        Assert.Equal(write, decision.Label == Label.Write);

        if (write)
        {
            Assert.True(RoslynClassifier.IsCandidate(input));
        }
        else
        {
            Assert.Empty(RoslynClassifier.Support(input, Label.Write));
        }
    }

    [Theory]
    [InlineData("decimal ProcessData(Invoice i) => i.Amount * i.Tax;", true)]
    [InlineData("decimal CalculateTax(Invoice i) => i.Amount * i.Tax;", false)]
    [InlineData("void HandleData(IOrderRepository repo) { repo.UpdateAsync(); }", true)]
    [InlineData("void Save(IOrderRepository repo) { repo.UpdateAsync(); }", false)]
    [InlineData("void ProcessData(Order order) { Log(order.Status); }", false)]
    [InlineData("int ProcessData(int result) => result;", false)]
    public void VagueNamesRequireSpecificEvidence(string member, bool vague)
    {
        var input = Sample(member);
        var decision = RoslynClassifier.Predict(input);

        Assert.Equal(vague, decision.Label == Label.Vague);

        if (vague)
        {
            Assert.True(RoslynClassifier.IsCandidate(input));
        }
    }

    [Fact]
    public void ConcealedWriteTakesPriorityAndIncludesBoundCall()
    {
        var input = Sample("""
            async Task<int> GetMaximumAsync(Order order, IOrderRepository repo)
            {
                order.Status = 1;
                await repo.UpdateAsync();
                return Math.Min(1, order.Status);
            }
            """);
        var decision = RoslynClassifier.Predict(input);
        var evidence = decision.EvidenceIds.Select(id => input.Operations.Single(f => f.Id == id)).ToArray();

        Assert.Equal(Label.Write, decision.Label);
        Assert.Equal("Order.Status", evidence[0].Target);
        Assert.Equal("IOrderRepository.UpdateAsync", evidence[1].Target);
        Assert.NotEmpty(RoslynClassifier.Support(input, Label.Contradiction));
    }

    [Fact]
    public void LocationUsesPhysicalUtf16AndOnlySanitizedFactsCrossTheBoundary()
    {
        const string expression = "Math.Min(n, 789123)";
        const string source = """
            using System;
            class Client
            {
                /* 😀 */ int GetMålingMaximum(int n) { var s = "private data"; return Math.Min(n, 789123); }
            }
            """;
        var method = Assert.Single(Extract(source).Methods);
        var text = JsonSerializer.Serialize(method.Input);
        var prediction = RoslynClassifier.Predict(method.Input);
        var position = method.Evidence[Assert.Single(prediction.EvidenceIds)];

        Assert.Equal("GetMålingMaximum", source.Substring(method.Identifier.Start, method.Identifier.Length));
        Assert.Equal(4, method.Identifier.Line);
        Assert.Equal(source.Split('\n')[3].IndexOf("Get", StringComparison.Ordinal) + 1, method.Identifier.Column);
        Assert.Equal(expression, source.Substring(position.Start, position.Length));
        Assert.DoesNotContain("private", text);
        Assert.DoesNotContain("789123", text);
        Assert.DoesNotContain("File.cs", text);
        Assert.DoesNotContain("😀", text);
    }

    [Fact]
    public void SkipsContractsAndMissingBodiesButKeepsOrdinaryOverloads()
    {
        var result = Extract("""
            interface IEvent { void Handle(); }
            abstract class A { public abstract void Run(); }
            class B : A, IEvent
            {
                public override void Run() { }
                public void Handle() { }
                public void Handle(int value) { }
                public void Handle(string value) { }
            }
            """);

        Assert.Equal(2, result.Skips["noBody"]);
        Assert.Equal(2, result.Skips["contract"]);
        Assert.Equal(2, result.Methods.Select(m => m.Symbol).Distinct().Count());
        Assert.Equal(2, result.Methods.Select(m => m.Input.CaseId).Distinct().Count());
    }

    [Fact]
    public void LinkedFilesAndTargetFrameworksDoNotCollide()
    {
        const string source = "public class C { int Count() => 5; }";
        var first = Assert.Single(Extract(source).Methods);
        var second = Assert.Single(Extract(source, project: "Other.csproj").Methods);
        var third = Assert.Single(Extract(source, framework: "net9.0").Methods);

        Assert.NotEqual(first.Input.CaseId, second.Input.CaseId);
        Assert.NotEqual(first.Input.CaseId, third.Input.CaseId);
        Assert.Equal(first.Input.CaseId, Assert.Single(Extract(source).Methods).Input.CaseId);
    }

    [Fact]
    public void ReferenceOnlyEditRebindsWithUnchangedCaller()
    {
        const string source = """
            using System;
            using static System.Math;
            class Query : Fallback { int GetMaximum(int n) => Min(n, n); }
            """;
        var first = Extract(source, "public class Fallback { }");
        var second = Extract(source, "public class Fallback { public static int Min(int a, int b) => a; }");

        Assert.Equal(Label.Contradiction, RoslynClassifier.Predict(Assert.Single(first.Methods).Input).Label);
        Assert.Equal(Label.Clear, RoslynClassifier.Predict(Assert.Single(second.Methods).Input).Label);
    }

    [Fact]
    public void SelfReferencesAreMarkedAndNestedBodiesAreAbsent()
    {
        var input = Sample("""
            int Count(int x)
            {
                Action callback = () => Log(x);
                return Count(x - 1);
            }
            """);

        Assert.DoesNotContain(input.Operations, f => f.Target.Contains("Log"));
        Assert.All(input.Operations.Where(f => f.Kind is OperationKind.Call or OperationKind.Return),
            f => Assert.True(f.IsSelf));
        Assert.Contains(input.Operations, f => f.IsSelf);
    }

    [Fact]
    public async Task BoundedInputsAbstainAndHonorCancellation()
    {
        var body = string.Concat(Enumerable.Repeat("Status++; ", 200));
        var input = Sample($"bool IsValid() {{ {body} return true; }}");
        var classifier = new RoslynClassifier();
        var result = Assert.Single(await ResponseCheck.RunAsync(classifier, [input], default));

        Assert.True(input.Truncated);
        Assert.True(input.Operations.Length < 200);
        Assert.Equal(Label.Uncertain, result.Label);
        Assert.Empty(RoslynClassifier.Support(input, Label.Write));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            classifier.ClassifyAsync([input], new CancellationToken(canceled: true)));
    }

    private static MethodInput Sample(string member)
    {
        var source = $$"""
            using System;
            using System.Linq;
            using System.Threading.Tasks;
            class Query
            {
                {{member}}
                int Status;
                int _cache;
                static bool Ready;
                void Log(int x) { }
            }
            class Order { public int Status { get; set; } }
            class Invoice { public decimal Amount, Tax; }
            interface IOrderRepository { Task UpdateAsync(); }
            """;

        return Extract(source).Methods[0].Input;
    }

    private static Extraction Extract(string source, string? dependency = null,
        string project = "App.csproj", string framework = "net10.0")
    {
        var tree = CSharpSyntaxTree.ParseText(source);
        var compilation = CSharpCompilation.Create("App", [tree], References, Settings);

        if (dependency != null)
        {
            var library = CSharpCompilation.Create("Library", [CSharpSyntaxTree.ParseText(dependency)],
                References, Settings);
            compilation = compilation.AddReferences(library.ToMetadataReference());
        }

        Assert.DoesNotContain(compilation.GetDiagnostics(), d => d.Severity == DiagnosticSeverity.Error);

        return MethodExtractor.Extract(compilation.GetSemanticModel(tree), project, framework, "File.cs", "test", default);
    }
}
