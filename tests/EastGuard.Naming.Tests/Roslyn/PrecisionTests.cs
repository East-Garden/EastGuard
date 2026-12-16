using EastGuard.Naming.Roslyn;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace EastGuard.Naming.Tests.Roslyn;

public sealed class PrecisionTests
{
    private static readonly MetadataReference[] References =
    [
        MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(Enumerable).Assembly.Location),
        MetadataReference.CreateFromFile(Path.Combine(Path.GetDirectoryName(typeof(object).Assembly.Location)!,
            "System.Runtime.dll"))
    ];

    [Theory]
    [InlineData("string GetCode(Item item) { item.Code ??= Make(); return item.Code; }", "W1", "item.Code")]
    [InlineData("int CurrentPage() => ++_page;", "Current", "_page")]
    [InlineData("int CurrentPage() => _page--;", "Current", "_page")]
    [InlineData("string PreviewTitle(string text) { _title = text.Trim(); _dirty = true; return _title; }",
        "Preview", "_title")]
    public void QueryCitesExternalMutation(string source, string change, string target)
    {
        var method = Bind(source);
        Assert.Equal(Label.Clear, RoslynClassifier.Predict(method.Input).Label);
        var prediction = RoslynClassifier.PredictLocal(method);
        Assert.Equal(Label.Write, prediction.Label);
        Assert.Equal(change, method.Refinement!.Change.ToString());
        var review = Explanations.Resolve(method, prediction);
        Assert.Equal("EXP-NAM-002", review.Rule);
        Assert.Equal(target, Span(source, review.Evidence[0]));
        Assert.Contains(change == "W1" ? "may assign" : "changes", review.Reason);
    }

    [Theory]
    [InlineData("string GetCode(Item item) { item.Code ??= Make(); return _title; }")]
    [InlineData("string GetCode(Item item) { item = new Item(); item.Code ??= Make(); return item.Code; }")]
    [InlineData("string GetCode(Item item) { var copy=item; copy.Code ??= Make(); return copy.Code; }")]
    [InlineData("string GetCode(Item a, Item b) { a.Code ??= Make(); return b.Code; }")]
    [InlineData("string GetCode(Item item) { item.Next.Code ??= Make(); return item.Next.Code; }")]
    [InlineData("string GetCode(Item item) { if(false) item.Code ??= Make(); return item.Code; }")]
    [InlineData("string GetCode() { _cache ??= Make(); return _cache; }")]
    [InlineData("string GetCode(Value item) { item.Code ??= Make(); return item.Code; }")]
    [InlineData("string GetCode(Item item) { Action save = () => item.Code ??= Make(); return item.Code; }")]
    [InlineData("string GetOrCreateCode(Item item) { item.Code ??= Make(); return item.Code; }")]
    [InlineData("string GetOrAdd(Item item) { item.Code ??= Make(); return item.Code; }")]
    [InlineData("string GenerateCode(Item item) { item.Code ??= Make(); return item.Code; }")]
    [InlineData("int CurrentPage() => _page;")]
    [InlineData("int CurrentCount() => ++_page;")]
    [InlineData("int CurrentPage() { Func<int> change = () => ++_page; return _page; }")]
    [InlineData("int CurrentPage() { int _page = 1; return ++_page; }")]
    [InlineData("string PreviewTitle(string text) => text.Trim();")]
    [InlineData("string PreviewTitle(string text) { _title = text; _cache = text; return _title; }")]
    [InlineData("string PreviewAndApply(string text) { _title = text; _dirty = true; return _title; }")]
    [InlineData("string PreviewTitle(string text) { _title = Make(); _dirty = true; return _title; }")]
    public void ProtectQueryControls(string source) => AssertClear(source);

    [Theory]
    [InlineData("IEnumerable<Guid> Union(Guid[] a, Guid[] b) => a.Intersect(b);", "Sets", "a.Intersect(b)")]
    [InlineData("double GetAverage(double[] a) => a.Sum();", "Aggregate", "a.Sum()")]
    [InlineData("double CalculateSum(int[] a) => Enumerable.Average(a);", "Aggregate", "Enumerable.Average(a)")]
    [InlineData("IEnumerable<int> TakePage(int[] a, int n) => a.Skip(n);", "Take", "a.Skip(n)")]
    [InlineData("string GetDirectory(string p) => Path.GetExtension(p);", "Paths", "Path.GetExtension(p)")]
    [InlineData("string GetExtension(string p) => Path.GetFileName(p);", "Paths", "Path.GetFileName(p)")]
    [InlineData("float Sin(float angle) => MathF.Cos(angle);", "Trig", "MathF.Cos(angle)")]
    [InlineData("double Cosine(double angle) => Math.Sin(angle);", "Trig", "Math.Sin(angle)")]
    [InlineData("string TrimEnd(string s) => s.TrimStart();", "Trim", "s.TrimStart()")]
    [InlineData("string RemoveLeading(string s, char c) => s.TrimEnd(c);", "Trim", "s.TrimEnd(c)")]
    [InlineData("int[] SkipRows(int[] a, int n) => a.Take(n).ToArray();", "SkipArray", "a.Take(n)")]
    [InlineData("int[] SortAscending(int[] a) => a.OrderByDescending(x => x).ToArray();",
        "OrderArray", "a.OrderByDescending(x => x)")]
    [InlineData("int Increment(int x) => x - 1;", "Step", "x - 1")]
    [InlineData("long Decrement(long x) => checked(x + 1);", "Step", "x + 1")]
    [InlineData("bool IsPositive(decimal x) => x < 0;", "Sign", "x < 0")]
    [InlineData("bool IsOdd(int x) => x % 2 == 0;", "Parity", "x % 2 == 0")]
    public void DirectOppositeCitesDecisiveOperation(string source, string pattern, string decisive)
    {
        var method = Bind(source, Refinement.Parse(pattern));
        var result = RoslynClassifier.PredictLocal(method);
        Assert.Equal(Label.Contradiction, result.Label);
        Assert.Equal(pattern, method.Refinement!.Change.ToString());
        var review = Explanations.Resolve(method, result);
        Assert.Equal("EXP-NAM-001", review.Rule);
        Assert.Equal(decisive, Span(source, review.Evidence[0]));

        if (pattern.EndsWith("Array", StringComparison.Ordinal))
        {
            Assert.Equal(decisive + ".ToArray()", Span(source, review.Evidence[1]));
            var invalid = result with { EvidenceIds = [result.EvidenceIds[1]] };
            Assert.Throws<InvalidDataException>(() => ResponseCheck.ValidateLocal(method, invalid));
            Assert.Throws<InvalidDataException>(() => Explanations.Resolve(method, invalid));
        }
    }

    [Theory]
    [InlineData("IEnumerable<int> Intersection(int[] a, int[] b) => a.Intersect(b);")]
    [InlineData("IEnumerable<int> Union(int[] a, int[] b) => a.Intersect(b, EqualityComparer<int>.Default);")]
    [InlineData("double GetAverage(double[] a) => a.Sum() / a.Length;")]
    [InlineData("double GetAverage(double[] a) { if (a.Length == 1) return a.Sum(); return a.Average(); }")]
    [InlineData("double GetAverage(double[] a) => a.Select(x => x/a.Length).Sum();")]
    [InlineData("double GetSummary(double[] a) => a.Average();")]
    [InlineData("IEnumerable<int> TakePage(int[] a, int n) => a.Skip(n).Take(n);")]
    [InlineData("string GetDirectory(string p) => Path.GetDirectoryName(p) ?? p;")]
    [InlineData("float Sin(float a) => MathF.Cos(MathF.PI / 2 - a);")]
    [InlineData("double Sin(double x) => Math.Cos(x); class Math { public static double Cos(double x) => x; }")]
    [InlineData("string RemoveTrailing(string s, char c) => s.TrimEnd(c);")]
    [InlineData("int[] SkipRows(int[] a, int n) => a.Skip(n).Take(n).ToArray();")]
    [InlineData("int[] SortAscending(int[] a) => a.OrderByDescending(x => -x).ToArray();")]
    [InlineData("int[] SortAscending(int[] a) => a.OrderByDescending(x => x).Reverse().ToArray();")]
    [InlineData("int[] SortAscending(int[] a) => a.OrderByDescending(x => x, Comparer<int>.Default).ToArray();")]
    [InlineData("int Increment(int x) => x + 1;")]
    [InlineData("int Increment(int x, int n) => x - n;")]
    [InlineData("bool IsPositive(int x) => 0 < x;")]
    [InlineData("bool IsPositive(int? x) => x < 0;")]
    [InlineData("bool IsPositive(int x) => !(x < 0);")]
    [InlineData("bool IsOdd(int x) => x % 2 != 0;")]
    [InlineData("bool IsOdd(int x) => x % 3 == 0;")]
    [InlineData("bool IsOdd(int x) => x % 2 == 0 && x > 0;")]
    [InlineData("int Increment(int x) { x = -x; return x - 1; }")]
    public void ProtectResultControls(string source) => AssertClear(source);

    [Fact]
    public void RebindExtensionWhenOnlyDependencyChanges()
    {
        static MetadataReference Reference(string body) => CSharpCompilation.Create("Ext",
            [CSharpSyntaxTree.ParseText(body)], References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)).ToMetadataReference();

        const string member = "int GetAverage(int[] a) => a.Sum();";
        var first = Bind(member, Change.All, Reference("public class Marker { }"));
        var next = Bind(member, Change.All, Reference(
            "public static class Ops { public static int Sum(this int[] a) => 1; }"));
        Assert.Equal(Label.Contradiction, RoslynClassifier.PredictLocal(first).Label);
        Assert.Equal(Label.Clear, RoslynClassifier.PredictLocal(next).Label);
    }

    [Fact]
    public void ScalarQuantityIsProtectedWithoutLosingGenericWork()
    {
        const string input = "double CalculateWork(double p, double v) => p * v;";
        Assert.Equal(Label.Vague, RoslynClassifier.Predict(Bind(input).Input).Label);
        AssertClear(input);
        AssertClear("double ComputeWork(double a, double b) => a + b;");

        foreach (var name in new[] { "DoWork", "Run", "ComputeValue" })
        {
            var method = Bind(input.Replace("CalculateWork", name));
            Assert.Equal(Label.Vague, RoslynClassifier.PredictLocal(method).Label);
        }
    }

    [Theory]
    [InlineData("int Execute(Item a) => a.Values.Length;", "Length", "a.Values.Length")]
    [InlineData("decimal RunTask(decimal x, decimal y) => x < y ? y : x;", "LowerBound", "x < y ? y : x")]
    [InlineData("string ProcessInput(string s) => s.Replace('a','b');", "Replace", "s.Replace('a','b')")]
    [InlineData("int[] ProcessList(int[] a) => a.Where(n => n > 0).ToArray();", "Filter", "a.Where(n => n > 0)")]
    public void VagueNameRequiresSpecificOperation(string member, string change, string expected)
    {
        var method = Bind(member);
        Assert.Equal(Label.Clear, RoslynClassifier.Predict(method.Input).Label);
        var result = RoslynClassifier.PredictLocal(method);
        Assert.Equal(Label.Vague, result.Label);
        Assert.Equal(change, method.Refinement!.Change.ToString());
        var review = Explanations.Resolve(method, result);
        Assert.Equal("EXP-NAM-003", review.Rule);
        Assert.Equal(expected, Span(member, review.Evidence[0]));
        Assert.DoesNotContain("ToArray", review.Reason);
    }

    [Theory]
    [InlineData("int Execute(Item a) => a.Code.Length;")]
    [InlineData("int Execute(Holder h) => h.Length; public class Holder { public int Length; }")]
    [InlineData("int CountValues(Item a) => a.Values.Length;")]
    [InlineData("int RunTask(int x,int y) => x < y ? x : y;")]
    [InlineData("int RunTask(int x,int y) => x < y ? y : 0;")]
    [InlineData("int ApplyMinimumPrice(int x,int y) => x < y ? y : x;")]
    [InlineData("string ProcessInput(string s) => s;")]
    [InlineData("string StripSpaces(string s) => s.Replace(\" \",\"\");")]
    [InlineData("int[] FilterTitles(int[] a) => a.Where(n => n > 0).ToArray();")]
    [InlineData("int[] ProcessList(int[] a) => a.OrderBy(n => n).ToArray();")]
    [InlineData("string ProcessInput(string s) => s.Trim().Replace('a','b');")]
    public void ProtectVagueControls(string member) => AssertClear(member);

    [Fact]
    public void PriorityKeepsAnExternalWriteAboveAnOppositeResult()
    {
        var method = Bind("double GetAverage(double[] a) { _dirty = true; return a.Sum(); }");
        var prediction = RoslynClassifier.PredictLocal(method);
        Assert.Equal(Label.Write, prediction.Label);
        Assert.Equal("EXP-NAM-002", Explanations.Resolve(method, prediction).Rule);
    }

    [Theory]
    [InlineData("string PreviewTitle(string text) { try { _title=text; } catch { _dirty=true; } return _title; }")]
    [InlineData("string GetCode(Item item, int n) { (item,n)=(new Item(),0); item.Code ??= Make(); return item.Code; }")]
    [InlineData("string GetCode(Item item) { ref var alias = ref item; alias=new Item(); item.Code ??= Make(); return item.Code; }")]
    [InlineData("string GetCode(Item item) { void Reset() => item=new Item(); Reset(); item.Code ??= Make(); return item.Code; }")]
    [InlineData("double Sin(double x) { void Move() => x = Math.PI / 2 - x; Move(); return Math.Cos(x); }")]
    [InlineData("Num Increment(Num x) => x-1; class Num { public static Num operator -(Num x,int y) => x; }")]
    [InlineData("int RunTask(int x,int y) { x = -x; return x < y ? y : x; }")]
    [InlineData("string ProcessInput(string s) => s.Replace('a','a');")]
    [InlineData("int[] ProcessList(int[] a) => a.Where(_ => true).ToArray();")]
    public void RejectUnstableOrVacuousEvidence(string source) => AssertClear(source);

    [Fact]
    public void ProtectGenericProcessor()
    {
        var method = Bind("string ProcessInput(string s) => s.Replace('a','b');", owner: "DataProcessor<T>");
        Assert.Equal(Label.Clear, RoslynClassifier.PredictLocal(method).Label);
    }

    [Fact]
    public void ScoreEachDecisiveSpanWithoutArgumentsCommentsOrWrappers()
    {
        const string wrapped = "int[] SkipRows(int[] Skip,int n) => Skip.Take(/*Where*/ n).ToArray();";
        var method = Bind(wrapped);
        var prediction = RoslynClassifier.PredictLocal(method);
        Assert.True(Experiment.EvidenceMatches(method, prediction, Prefix + wrapped, ["Take"]));
        Assert.False(Experiment.EvidenceMatches(method, prediction, Prefix + wrapped, ["Where", "ToArray", "Skip"]));

        const string preview = "string PreviewTitle(string t) { _title=t; _dirty=true; return _title; }";
        method = Bind(preview);
        prediction = RoslynClassifier.PredictLocal(method);
        Assert.False(Experiment.EvidenceMatches(method, prediction, Prefix + preview, ["_title"]));
        Assert.True(Experiment.EvidenceMatches(method, prediction, Prefix + preview, ["_title", "_dirty"]));
    }

    [Fact]
    public void CiteBothConsistentReachableReturns()
    {
        const string source = "double Sin(double x) { if (x < 0) return Math.Cos(x); return Math.Cos(x); }";
        var method = Bind(source);
        var prediction = RoslynClassifier.PredictLocal(method);
        Assert.Equal(2, prediction.EvidenceIds.Length);
        Assert.True(Experiment.EvidenceMatches(method, prediction, Prefix + source, ["Cos"]));
        var unrelated = prediction with { EvidenceIds = [prediction.EvidenceIds[0], prediction.EvidenceIds[0]] };
        Assert.Throws<InvalidDataException>(() => ResponseCheck.ValidateLocal(method, unrelated));
    }

    private static void AssertClear(string source) =>
        Assert.Equal(Label.Clear, RoslynClassifier.PredictLocal(Bind(source)).Label);

    private const string Prefix = "using System; using System.Linq; using System.IO; " +
        "using System.Collections.Generic; class Query { ";

    private static string Span(string member, Position position) =>
        member.Substring(position.Start - Prefix.Length, position.Length);

    private static LocalMethod Bind(string member, Change changes = Change.All, MetadataReference? dependency = null,
        string owner = "Query")
    {
        var source = Prefix.Replace("Query", owner) + member + """
                int _page;
                string _title, _cache;
                bool _dirty;
                string Make() => "code";
            }
            class Item { public string Code { get; set; } public Item Next; public int[] Values; }
            struct Value { public string Code; }
            """;
        var tree = CSharpSyntaxTree.ParseText(source);
        var compilation = CSharpCompilation.Create("example", [tree], References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        if (dependency != null)
        {
            compilation = compilation.AddReferences(dependency);
        }

        Assert.Empty(compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error));

        return MethodExtractor.Extract(compilation.GetSemanticModel(tree), "App", "net10.0", "Test.cs",
            "test", default, changes).Methods[0];
    }
}
