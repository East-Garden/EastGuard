using EastGuard.Analysis.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace EastGuard.Tests;

public sealed class NamingChecksTests
{
    private static readonly CSharpCompilationOptions Settings = new(OutputKind.DynamicallyLinkedLibrary);
    private static readonly string RuntimeFolder = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
    private static readonly string RuntimePath = Path.Combine(RuntimeFolder, "System.Runtime.dll");
    private static readonly MetadataReference[] References =
    [
        MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(Enumerable).Assembly.Location),
        MetadataReference.CreateFromFile(RuntimePath)
    ];

    [Theory]
    [InlineData("/* 🎯 */ int GetMaximum(int a, int b) => Math.Min(a, b);", "Math.Min(a, b)", "Math.Min")]
    [InlineData("int GetFirst(int[] a) => a.Last();", "a.Last()", "Enumerable.Last")]
    [InlineData("bool IsEqual(int a, int b) => a != b;", "a != b", "NotEquals")]
    [InlineData("int Difference(int a, int b) => a + b;", "a + b", "Add")]
    [InlineData("IEnumerable<int> SortAscending(int[] a) => a.OrderByDescending(x => x);",
        "a.OrderByDescending(x => x)", "Enumerable.OrderByDescending")]
    [InlineData("int GetMinimum(int[] a) => a.Max(x => x);", "a.Max(x => x)", "Enumerable.Max")]
    [InlineData("Task<int> GetMinimumAsync(int x) => Task.FromResult(Math.Max(x, 2));", "Math.Max(x, 2)", "Math.Max")]
    [InlineData("IEnumerable<int> TakePage(int[] a, int n) => a.Skip(n);", "a.Skip(n)", "Enumerable.Skip")]
    [InlineData("string GetDirectory(string p) => Path.GetExtension(p);", "Path.GetExtension(p)", "Path.GetExtension")]
    [InlineData("string GetExtension(string p) => Path.GetFileName(p);", "Path.GetFileName(p)", "Path.GetFileName")]
    [InlineData("float Sin(float angle) => MathF.Cos(angle);", "MathF.Cos(angle)", "MathF.Cos")]
    [InlineData("double Cosine(double angle) => Math.Sin(angle);", "Math.Sin(angle)", "Math.Sin")]
    [InlineData("string TrimEnd(string s) => s.TrimStart();", "s.TrimStart()", "string.TrimStart")]
    [InlineData("string RemoveLeading(string s, char c) => s.TrimEnd(c);", "s.TrimEnd(c)", "string.TrimEnd")]
    [InlineData("int Increment(int x) => x - 1;", "x - 1", "subtracts one")]
    [InlineData("long Decrement(long x) => checked(x + 1);", "x + 1", "adds one")]
    [InlineData("bool IsOdd(int x) => x % 2 == 0;", "x % 2 == 0", "zero remainder")]
    public void Analyze_OppositeResult_CitesDirectOperation(string member, string expression, string description)
    {
        AssertReview(member, "EG0901", description, expression);
    }

    [Theory]
    [InlineData("int[] SkipRows(int[] a, int n) => a.Take(n).ToArray();", "a.Take(n)", "takes elements")]
    [InlineData("int[] SortAscending(int[] a) => a.OrderByDescending(x => x).ToArray();",
        "a.OrderByDescending(x => x)", "descending order")]
    public void Analyze_ArrayResult_CitesInnerOperationAndWrapper(string member, string inner, string description)
    {
        AssertReview(member, "EG0901", description, inner, inner + ".ToArray()");
    }

    [Fact]
    public void Analyze_ConsistentReturns_CitesBothReachableSites()
    {
        const string member = """
            double Sin(double x)
            {
                if (x < 0) return Math.Cos(x);
                return System.Math.Cos(x);
            }
            """;

        AssertReview(member, "EG0901", "Math.Cos", "Math.Cos(x)", "System.Math.Cos(x)");
    }

    [Theory]
    [InlineData("int GetMaximum(int a, int b) => Math.Max(a, b);")]
    [InlineData("bool IsNotEqual(int a, int b) => a != b;")]
    [InlineData("bool AreNotEqual(int a, int b) => a != b;")]
    [InlineData("int ApplyMinimumPrice(int x, int floor) => Math.Max(x, floor);")]
    [InlineData("int ClampToMaximum(int x, int max) => Math.Min(x, max);")]
    [InlineData("int Difference(int a, int b) { b = -b; return a + b; }")]
    [InlineData("int Difference(int a, int b) => a + -b;")]
    [InlineData("double Floor(double x) => Math.Ceiling(x - 0.5);")]
    [InlineData("int GetFirst(int[] a) => a.Reverse().Last();")]
    [InlineData("long GetMaximum(int[] a) => a.Min(x => -(long)x);")]
    [InlineData("IEnumerable<int> SortAscending(int[] a) => a.OrderByDescending(x => -(long)x);")]
    [InlineData("IEnumerable<int> SortAscending(int[] a, IComparer<int> c) => a.OrderByDescending(x => x, c);")]
    [InlineData("int GetMinimum(int[] a, IComparer<int> c) => a.Max(c);")]
    [InlineData("int GetMaximum(int a, int b) => Math.Max(a, Math.Min(a, b));")]
    [InlineData("int GetMaximum(int x) { if (Math.Min(x, 2) > 0) return x; return Math.Max(x, 1); }")]
    [InlineData("int GetMaximum(int x) { int Min() => Math.Min(x, 1); return x; }")]
    [InlineData("double Sin(double x) { if (x < 0) return Math.Cos(x); return Math.Sin(x); }")]
    [InlineData("double Sin(double x) { if (false) return Math.Cos(x); return x; }")]
    [InlineData("double Sin(double x) { void Change() => x = Math.PI / 2 - x; Change(); return Math.Cos(x); }")]
    [InlineData("float Sin(float x) => MathF.Cos(MathF.PI / 2 - x);")]
    [InlineData("double Sin(double x) => Math.Cos(x); class Math { public static double Cos(double x) => x; }")]
    [InlineData("IEnumerable<int> TakePage(int[] a, int n) => a.Skip(n).Take(n);")]
    [InlineData("string GetDirectory(string p) => Path.GetDirectoryName(p) ?? p;")]
    [InlineData("string RemoveTrailing(string s, char c) => s.TrimEnd(c);")]
    [InlineData("int[] SkipRows(int[] a, int n) => a.Skip(n).Take(n).ToArray();")]
    [InlineData("int[] SortAscending(int[] a) => a.OrderByDescending(x => -x).ToArray();")]
    [InlineData("int[] SortAscending(int[] a) => a.OrderByDescending(x => x).Reverse().ToArray();")]
    [InlineData("int[] SortAscending(int[] a) => a.OrderByDescending(x => x, Comparer<int>.Default).ToArray();")]
    [InlineData("int Increment(int x) => x + 1;")]
    [InlineData("int Increment(int x, int n) => x - n;")]
    [InlineData("int Increment(int x) { x = -x; return x - 1; }")]
    [InlineData("int? Increment(int? x) => x - 1;")]
    [InlineData("Num Increment(Num x) => x - 1; class Num { public static Num operator -(Num x, int y) => x; }")]
    [InlineData("bool IsOdd(int x) => x % 2 != 0;")]
    [InlineData("bool IsOdd(int x) => x % 3 == 0;")]
    [InlineData("bool IsOdd(int x) => x % 2 == 0 && x > 0;")]
    public void Analyze_UnprovenContradiction_SkipsReview(string member)
    {
        var tree = CreateTree(member);
        var reviews = Analyze(tree);

        Assert.Empty(reviews);
    }

    [Fact]
    public void Analyze_SameFullyQualifiedName_RejectsUserDefinedFrameworkLookalike()
    {
        var tree = CSharpSyntaxTree.ParseText("""
            namespace System
            {
                public static class Math { public static double Cos(double x) => x; }
            }
            class Query { double Sin(double x) => System.Math.Cos(x); }
            """);

        var reviews = Analyze(tree);
        Assert.Empty(reviews);
    }

    [Fact]
    public void Analyze_UnchangedCaller_RebindsLinqExtensionAfterDependencyEdit()
    {
        var tree = CreateTree("IEnumerable<int> TakePage(int[] a, int n) => a.Skip(n);");
        var first = CSharpCompilation.Create("Helpers", [CSharpSyntaxTree.ParseText("public class Marker { }")],
            References, Settings);
        var replacement = CSharpSyntaxTree.ParseText("""
            public static class Custom
            {
                public static int[] Skip(this int[] a, int n) => a;
            }
            """);
        var second = first.ReplaceSyntaxTree(first.SyntaxTrees.Single(), replacement);

        var original = Analyze(tree, first.ToMetadataReference());
        var changed = Analyze(tree, second.ToMetadataReference());

        Assert.Equal("EG0901", Assert.Single(original).Id);
        Assert.Empty(changed);
    }

    [Theory]
    [InlineData("bool IsReady(Item item) { item.Count = 1; return true; }", "item.Count", "Item.Count")]
    [InlineData("Task<int> LoadAsync() { _page = 1; return Task.FromResult(_page); }", "_page", "Query._page")]
    [InlineData("ValueTask<int> Load() { _page = 1; return new(_page); }", "_page", "Query._page")]
    [InlineData("bool IsReady(Item i, Item j) { Reset(out j); i.Count = 1; return true; }", "i.Count", "Item.Count")]
    [InlineData("string GetCode(Item i) { i.Code = Make(); return i.Code; }", "i.Code", "Item.Code")]
    [InlineData("bool CanCreate(Item i) { i.Count++; return true; }", "i.Count", "Item.Count")]
    [InlineData("int GetFirst(int[] a) { a[0] = 0; return a[0]; }", "a[0]", "writes to")]
    [InlineData("bool IsReady() { _page++; return true; }", "_page", "Query._page")]
    [InlineData("bool IsReady(ref int count) { count = 1; return true; }", "count", "writes to")]
    [InlineData("string GetCode(Item item) { item.Code ??= Make(); return item.Code; }", "item.Code",
        "may assign Item.Code when it is missing")]
    [InlineData("int CurrentPage() => ++_page;", "_page", "changes _page")]
    [InlineData("int CurrentPage() => _page--;", "_page", "changes _page")]
    public void Analyze_QueryWithWrite_CitesOriginalTarget(string member, string target, string description)
    {
        AssertReview(member, "EG0902", description, target);
    }

    [Fact]
    public void Analyze_ConcealedWriteTakesPriority_CitesWriteAndPersistenceCall()
    {
        const string member = """
            async Task<int> GetMaximumAsync(Item item, IStore store)
            {
                item.Count = 1;
                await store.UpdateAsync();
                return Math.Min(1, item.Count);
            }
            """;

        var review = AssertReview(member, "EG0902", "Item.Count", "item.Count", "store.UpdateAsync()");

        Assert.Contains("IStore.UpdateAsync", review.Message);
    }

    [Theory]
    [InlineData("bool IsReady(Item item) { if (false) item.Count = 1; return true; }")]
    [InlineData("bool IsReady(Item i) { Reset(out i); i.Count = 1; return true; }")]
    [InlineData("bool IsReady(Item i) { Replace(ref i); i.Count++; return true; }")]
    [InlineData("bool IsReady(Item i) { (i, _) = (new Item(), 0); i.Count = 1; return true; }")]
    [InlineData("bool IsReady(Item i) { ref var r = ref i; r = new Item(); i.Count = 1; return true; }")]
    [InlineData("bool IsReady(Item i) { void Change() => i = new(); Change(); i.Count = 1; return true; }")]
    [InlineData("bool IsReady(Item i) { Action change = () => i = new(); change(); i.Count = 1; return true; }")]
    [InlineData("void LoadItems() { _page = 1; }")]
    [InlineData("async Task LoadAsync() { _page = await Task.FromResult(1); }")]
    [InlineData("Task Load() { _page = 1; return Task.CompletedTask; }")]
    [InlineData("ValueTask Load() { _page = 1; return default; }")]
    [InlineData("string GetOrCreateCode(Item i) { if (i.Code == null) i.Code = Make(); return i.Code; }")]
    [InlineData("string GetOrInitializeCode(Item i) { i.Code = Make(); return i.Code; }")]
    [InlineData("string GetOrInitializeCode(Item i) { i.Code ??= Make(); return i.Code; }")]
    [InlineData("string GetCode(Item i) { Reset(out i); i.Code ??= Make(); return i.Code; }")]
    [InlineData("bool IsReady() { var item = new Item(); item.Count++; return true; }")]
    [InlineData("bool IsReady() { _cache = Make(); return true; }")]
    [InlineData("bool IsReady(IStore store) { store.UpdateAsync(); return true; }")]
    [InlineData("bool ValidateAndSave(Item item) { item.Count = 1; return true; }")]
    [InlineData("string GetCode(Item a, Item b) { a.Code ??= Make(); return b.Code; }")]
    [InlineData("string GetCode(Item i) { i = new Item(); i.Code ??= Make(); return i.Code; }")]
    [InlineData("string GetCode(Item i) { (i, _) = (new Item(), 0); i.Code ??= Make(); return i.Code; }")]
    [InlineData("string GetCode(Item i) { ref var r = ref i; r = new Item(); i.Code ??= Make(); return i.Code; }")]
    [InlineData("string GetCode(Item i) { void Reset() => i = new(); Reset(); i.Code ??= Make(); return i.Code; }")]
    [InlineData("string GetCode(Item i) { i.Next.Code ??= Make(); return i.Next.Code; }")]
    [InlineData("string GetCode(Item i) { var copy = i; copy.Code ??= Make(); return copy.Code; }")]
    [InlineData("string GetCode(Item i) { if (false) i.Code ??= Make(); return i.Code; }")]
    [InlineData("string GetCode(Item i) { Action save = () => i.Code ??= Make(); return i.Code; }")]
    [InlineData("string GetCode(Value i) { i.Code ??= Make(); return i.Code; }")]
    [InlineData("string GetCode() { _cache ??= Make(); return _cache; }")]
    [InlineData("string GetOrCreateCode(Item i) { i.Code ??= Make(); return i.Code; }")]
    [InlineData("string GetOrAdd(Item i) { i.Code ??= Make(); return i.Code; }")]
    [InlineData("int CurrentPage() => _page;")]
    [InlineData("int CurrentCount() => ++_page;")]
    [InlineData("int CurrentPage() { Func<int> change = () => ++_page; return _page; }")]
    [InlineData("int CurrentPage() { int _page = 1; return ++_page; }")]
    public void Analyze_AnnouncedOrUnprovenWrite_SkipsReview(string member)
    {
        var tree = CreateTree(member);
        var reviews = Analyze(tree);

        Assert.Empty(reviews);
    }

    [Theory]
    [InlineData("double DoWork(double p, double v) => p * v;", "p * v", "Multiply")]
    [InlineData("double Run(double p, double v) => p * v;", "p * v", "Multiply")]
    [InlineData("double ComputeValue(double p, double v) => p * v;", "p * v", "Multiply")]
    [InlineData("int Execute(Item a) => a.Values.Length;", "a.Values.Length", "length of Values")]
    [InlineData("decimal RunTask(decimal x, decimal y) => x < y ? y : x;", "x < y ? y : x", "greater of two arguments")]
    [InlineData("string ProcessInput(string s) => s.Replace('a', 'b');", "s.Replace('a', 'b')", "string.Replace")]
    [InlineData("int[] ProcessList(int[] a) => a.Where(n => n > 0).ToArray();", "a.Where(n => n > 0)", "Where")]
    public void Analyze_VagueName_CitesSpecificBehavior(string member, string expression, string description)
    {
        var review = AssertReview(member, "EG0903", description, expression);

        Assert.DoesNotContain("ToArray", review.Message);
    }

    [Theory]
    [InlineData("double CalculateWork(double p, double v) => p * v;")]
    [InlineData("double ComputeWork(double p, double v) => p + v;")]
    [InlineData("int Execute(Item a) => a.Code.Length;")]
    [InlineData("int Execute(Holder h) => h.Length; public class Holder { public int Length => 1; }")]
    [InlineData("int CountValues(Item a) => a.Values.Length;")]
    [InlineData("int RunTask(int x, int y) => x < y ? x : y;")]
    [InlineData("int RunTask(int x, int y) { x = -x; return x < y ? y : x; }")]
    [InlineData("int ApplyMinimumPrice(int x, int y) => x < y ? y : x;")]
    [InlineData("string ProcessInput(string s) => s;")]
    [InlineData("string ProcessInput(string s) => s.Replace('a', 'a');")]
    [InlineData("string StripSpaces(string s) => s.Replace(' ', '-');")]
    [InlineData("int[] FilterTitles(int[] a) => a.Where(n => n > 0).ToArray();")]
    [InlineData("int[] ProcessList(int[] a) => a.Where(_ => true).ToArray();")]
    [InlineData("int[] ProcessList(int[] a) => a.OrderBy(n => n).ToArray();")]
    public void Analyze_MeaningfulNameOrInsufficientEvidence_SkipsReview(string member)
    {
        var tree = CreateTree(member);
        var reviews = Analyze(tree);

        Assert.Empty(reviews);
    }

    [Theory]
    [InlineData("string PreviewTitle(string text) { _title = text; _dirty = true; return _title; }")]
    [InlineData("IEnumerable<int> Union(int[] a, int[] b) => a.Intersect(b);")]
    [InlineData("double GetAverage(double[] a) => a.Sum();")]
    [InlineData("double CalculateSum(int[] a) => a.Average();")]
    [InlineData("bool IsPositive(int x) => x < 0;")]
    public void Analyze_UnsupportedPromises_LeaveForManualReview(string member)
    {
        var tree = CreateTree(member);
        var reviews = Analyze(tree);

        Assert.Empty(reviews);
    }

    [Fact]
    public void Analyze_ContractsAndCallbacks_ReviewsOnlyOrdinaryOverload()
    {
        var tree = CSharpSyntaxTree.ParseText("""
            interface IStage { int Run(int x); }
            abstract class Stage { public abstract int Execute(int x); }
            class TestAttribute : System.Attribute { }
            class Context : Stage, IStage
            {
                public override int Execute(int x) => x * 2;
                public int Run(int x) => x * 3;
                [Test] public int DoWork(int x) => x * 4;
                public int Run(int x, int y) => x * y;
            }
            class DataProcessor<T>
            {
                public string ProcessInput(string value) => value.Replace('a', 'b');
            }
            """);

        var reviews = Analyze(tree);
        var review = Assert.Single(reviews);

        Assert.Equal("EG0903", review.Id);
        var evidenceSpan = Assert.Single(review.Evidence);
        Assert.Equal("x * y", tree.GetText().ToString(evidenceSpan));
    }

    [Fact]
    public void Analyze_ComplexMethod_SkipsPartialEvidenceAndHonorsCancellation()
    {
        var body = string.Concat(Enumerable.Repeat("_page++; ", 200));
        var tree = CreateTree($"bool IsReady() {{ {body} return true; }}");

        var reviews = Analyze(tree);
        Assert.Empty(reviews);
        Assert.ThrowsAny<OperationCanceledException>(() => Analyze(tree, token: new CancellationToken(canceled: true)));
    }

    private static NamingReview AssertReview(string member, string id, string description, params string[] evidence)
    {
        var tree = CreateTree(member);
        var method = tree.GetCompilationUnitRoot().DescendantNodes()
            .OfType<MethodDeclarationSyntax>()
            .First();
        var source = tree.GetText().ToString();
        var start = method.Body?.SpanStart ?? method.ExpressionBody!.Expression.SpanStart;

        var reviews = Analyze(tree);
        var review = Assert.Single(reviews);

        Assert.Equal(id, review.Id);
        Assert.Equal(method.Identifier.Span, review.Identifier);
        Assert.Contains(description, review.Message);
        Assert.EndsWith("?", review.Message);
        Assert.Equal(evidence.Select(e => new TextSpan(source.IndexOf(e, start, StringComparison.Ordinal), e.Length)),
            review.Evidence);

        return review;
    }

    private static SyntaxTree CreateTree(string member) => CSharpSyntaxTree.ParseText($$"""
        using System;
        using System.IO;
        using System.Linq;
        using System.Collections.Generic;
        using System.Threading.Tasks;
        class Query
        {
            {{member}}
            int _page;
            string _title, _cache;
            bool _dirty;
            string Make() => "code";
            void Reset(out Item item) => item = new();
            void Replace(ref Item item) => item = new();
        }
        class Item { public int Count; public string Code { get; set; } public Item Next; public int[] Values; }
        struct Value { public string Code; }
        interface IStore { Task UpdateAsync(); }
        """);

    private static NamingReview[] Analyze(SyntaxTree tree, MetadataReference? reference = null,
        CancellationToken token = default)
    {
        var compilation = CSharpCompilation.Create("Sample", [tree], References, Settings);

        if (reference != null)
        {
            compilation = compilation.AddReferences(reference);
        }

        Assert.DoesNotContain(compilation.GetDiagnostics(), d => d.Severity == DiagnosticSeverity.Error);

        return NamingChecks.Analyze(tree.GetCompilationUnitRoot(), compilation.GetSemanticModel(tree), token).ToArray();
    }
}
