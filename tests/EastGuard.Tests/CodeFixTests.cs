using System.Collections.Immutable;
using EastGuard.Analysis;
using EastGuard.CodeFixes;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace EastGuard.Tests;

public sealed class CodeFixTests
{
    private const string Test = "class FactAttribute : System.Attribute {} class C { [Fact] void Run() { ";
    private const string TaskImport = "using System.Threading.Tasks; ";
    private const string TokenImport = "using System.Threading; ";
    private const string Methods = "class C { private void A() {} public void B() {} }";
    private const string ContextFactory = "using System.IO; class C { MemoryStream CreateDbContext() => new(); ";

    public static IEnumerable<object[]> Examples =>
    [
        ["EG0001", "class C { int M() { int F() => 5; return F(); } }", "private static int F()"],
        ["EG0001", "class C { int M() { int F(int n) => n > 0 ? F(n - 1) : 0; return F(2); } }",
            "private static int F(int n)"],
        ["EG0001", "static class Helpers { public static int F() => 1; } " +
            "class C { int Other() => Helpers.F(); int M() { int F() => 2; return F(); } }", "private static int F()"],
        ["EG0003", "#region A\nclass C {} // keep\n#endregion\n", "class C {} // keep\n"],
        ["EG0004", "class C { void M(bool b) { if (b) return; } }", "if (b)\n{\n    return;\n}"],
        ["EG0004", "class C { void M(bool b) { if (b) {} else return; } }", "else\n{"],
        ["EG0004", "class C { void M() { do break; while (true); } }", "do\n{\n    break;\n}\nwhile"],
        ["EG0004", "class C { void M() { while (true) break; // keep\n} }", "break; // keep\n}"],
        ["EG0004", "class C { void M() { for (;;) break; } }", "for (;;)\n{"],
        ["EG0004", "class C { void M(int[] x) { foreach (var i in x) M(x); } }", "in x)\n{"],
        ["EG0005", "namespace A\n{\n    class C {}\n}\n", "namespace A;\n\nclass C {}"],
        ["EG0006", "class C { string Name = \"" + new string('a', 100) + "\"; }", "=\n    \""],
        ["EG0007", "class C {}", "namespace Example;"],
        ["EG0008", "using System.Linq; class C { int M(int[] x) => x.Skip(1).Count(); }", "x\n    .Skip(1)\n    .Count()"],
        ["EG0009", "class C { int[] x = [1, /*keep*/]; }", "[1 /*keep*/]"],
        ["EG0010", "class C { int F() { var x = 1;\r\n return x; } }", ";\r\n\r\n return x;"],
        ["EG0106", "class FooModel { public int X { get; set; } }", "get; init;"],
        ["EG0115", "class ItemRepository { int? GetCount() => null; }", "FindCount()"],
        ["EG0116", "class ItemRepository { int Get(int id) => id; }", "GetById(int id)"],
        ["EG0119", "class C { private int M() => 5; }", "private static int M()"],
        ["EG0120", "class C { void M() { Use(System.Math.Abs(-2)); } void Use(int n) {} }", "Use(absResult)"],
        ["EG0341", "class C { void M() { M2(F()); } int F() => 3; void M2(int n) {} }", "M2(fResult)"],
        ["EG0341", "partial class C { partial void Consume(int x); partial void Consume(int x) {} " +
            "int Compute() => 3; void M() { Consume(Compute()); } }", "Consume(computeResult);"],
        ["EG0124", "class C { int M() { var ctx = 3; return ctx; } }", "return context;"],
        ["EG0125", "using System; class C { Func<int,Func<int,int>> M() => a => b => a + b; }", "item => a + item"],
        ["EG0128", "class C { private int Count; int M() => Count; }", "=> _count;"],
        ["EG0129", "class C { public int UserID { get; } }", "UserId"],
        ["EG0130", "class C { void M(int[] Items) { foreach (var items in Items) M([items]); } }", "M([currentItems])"],
        ["EG0131", "class C { void M() { C value = new(); } }", "var value = new C();"],
        ["EG0131", "class C { void M() { int value = 2; } }", "var value = 2;"],
        ["EG0132", "class C { int[] Items { get; } = new int[] { 1, 2 }; }", "[ 1, 2 ]"],
        ["EG0138", "class C { int M(bool a, bool b) { return a ? 1 : b ? 2 : 3; } }", "return b ? 2 : 3;"],
        ["EG0139", "class C { int M(int x) { if (x == 1) return 2; else if (x == 2) return 1; else return 0; } }",
            "return x switch"],
        ["EG0139", "class C { int M(string x) { if (x == null) return 1; else if (x == \"a\") return 2; else return 3; } }",
            "return x switch"],
        ["EG0139", "class C { object M(int x) { if (x == 1) return (object)1; " +
            "else if (x == 2) return (object)2.5; else return (object)0; } }", "1 => (object)1"],
        ["EG0140", "class C { void M(object x) { if (null != x) {} } }", "if (x != null)"],
        ["EG0141", "using System.Linq; class C { object M(int[] x) => x.Where(v => v > 1 && v < 5); }",
            ".Where(v => v < 5)"],
        ["EG0142", "using System.Linq; class C { object M(int[] x) { return x.ToList().Select(v => v + 1); } }",
            "return selection.Select"],
        ["EG0146", "using System.Collections.Generic; interface IItemRepository { List<int> Items(); }", "IReadOnlyList<int>"],
        ["EG0150", "class IdValueObject { int X { get; set; } }", "get; init;"],
        ["EG0154", "class RequiredAttribute : System.Attribute {} class C { [Required] public int X { get; init; } }",
            "required int X"],
        ["EG0164", "public class AService : object {}", "internal class AService"],
        ["EG0178", "using System; class C { void M(object x) { ArgumentNullException.ThrowIfNull(x); } }",
            "throw new global::System.ArgumentNullException(nameof(x));"],
        ["EG0180", "class BusinessException : System.Exception {}", "abstract class BusinessException"],
        ["EG0183", "class C { string M(string x) => x == null ? \"none\" : x; }", "x ??"],
        ["EG0184", "#nullable enable\nclass C { int M() => 1!; }", "=> 1;"],
        ["EG0185", "#nullable enable\nclass C { int[]? M() => null; }", "int[] M() => [];"],
        ["EG0187", TaskImport + "class C { Task M() { return Task.Delay(1); } }", "async Task M() { await Task.Delay(1);"],
        ["EG0187", TaskImport + "class C { Task<int> M() => Task.FromResult(1); }", "=> await Task.FromResult(1);"],
        ["EG0188", TokenImport + "class C { private void M(CancellationToken token = default) {} }", "token)"],
        ["EG0190", TokenImport + "class C { void M(CancellationToken token) { while (true) {} } }", "token.ThrowIfCancellationRequested();"],
        ["EG0192", "class C { System.IO.MemoryStream CreateDbContext() => new(); void M() { var x = CreateDbContext(); } }",
            "using var x"],
        ["EG0192", ContextFactory + "void M() { var ctx = CreateDbContext(); ctx.Flush(); } }", "using var ctx"],
        ["EG0192", ContextFactory + "async System.Threading.Tasks.Task M() { var ctx = CreateDbContext(); " +
            "await ctx.FlushAsync(); } }", "using var ctx"],
        ["EG0192", ContextFactory + "MemoryStream ctx; object M() { var ctx = CreateDbContext(); " +
            "ctx.Flush(); return this.ctx; } }", "using var ctx"],
        ["EG0204", "public class ARepository {}", "internal class ARepository"],
        ["EG0230", "class AViewModel { static int X { get; set; } }", "int X"],
        ["EG0264", Test + "\n// Arrange\nM(); } void M() {} }", "\nM();"],
        ["EG0265", Test + "var sut = new C(); sut.Run(); } }", "c.Run()"],
        ["EG0306", "class C { void M() { M();\n// Act\nM(); } }", "M();\n\nM();"],
        ["EG0308", "interface I {\n/// <summary>Run</summary>\nvoid M(); } class C : I {\n" +
            "/// <summary>Run</summary>\npublic void M() {} }", "/// <inheritdoc />"],
        ["EG0309", "class C\n{\n    public void M(int x) { if (x < 0) throw new System.Exception(); }\n}", "x &lt; 0"],
        ["EG0313", "class C {\n    int x;\n}", "class C\n{"],
        ["EG0314", "class C { void M()\n{\n M();\n} }", "\n    M();"],
        ["EG0316", "class C { void M(int x, int y\n) {} }", "(\n    int x,\n    int y)"],
        ["EG0317", "class C { void M(int x, int y) { M(0, 0\n); } }", "M(\n    0,\n    0);"],
        ["EG0318", "class C { int A,B; C M() => new C { A=1, B=2 }; }", "{\n    A=1,\n    B=2\n}"],
        ["EG0320", "class C { void M() { M();\nif (true) {} } }", "M();\n\nif"],
        ["EG0322", "class C { [System.Obsolete]\n\nint A {get;} }", "[System.Obsolete]\nint A"],
        ["EG0323", Methods, "public void B() {} private"],
        ["EG0324", Methods, "public void B() {} private"],
        ["EG0329", "class Different {}", "Different.cs"],
        ["EG0330", "class C { int X { get; } int Id { get; } }", "int Id { get; } int X"],
        ["EG0332", "class C { void M(object x) { if (x is string) { var s = (string)x; } } }", "var s = matchedX;"],
        ["EG0332", "class C { void M(object x, object y) { ref object alias = ref y; " +
            "if (x is string) { alias = 1; var s = (string)x; } } }", "var s = matchedX;"],
        ["EG0338", "class C { public class D {} }", "private class D"],
        ["EG0340", "class C { void M(bool @event) { M(true); } }", "M(@event: true)"]
    ];

    [Theory]
    [MemberData(nameof(Examples))]
    public async Task Apply_SupportedFinding_CompilesAndClearsFinding(string id, string source, string expected)
    {
        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var actions = await ActionsAsync(document, id);
        var action = Assert.Single(actions);
        Assert.Equal(id, action.EquivalenceKey);
        var operations = await action.GetOperationsAsync(CancellationToken.None);
        var solution = Assert.Single(operations.OfType<ApplyChangesOperation>()).ChangedSolution;
        var changed = solution.GetDocument(document.Id)!;

        if (id == "EG0329")
        {
            Assert.Equal(expected, changed.Name);
            Assert.Equal(expected, changed.FilePath);
        }
        else
        {
            Assert.Contains(expected, (await changed.GetTextAsync()).ToString());
        }

        var afterFix = await DiagnosticsAsync(changed);
        Assert.DoesNotContain(afterFix, d => d.Id == id);
    }

    [Theory]
    [InlineData("EG0001", "class C { int M(int x) { int F() => x; return F(); } }")]
    [InlineData("EG0001", "class C { static int x; int M(int x) { int F() => x; return F(); } }")]
    [InlineData("EG0001", "class A { protected int F() => 1; } class B : A {} " +
        "class C : B { int Other() => F(); int M() { int F() => 2; return F(); } }")]
    [InlineData("EG0001", "class C { static int G() => 1; int M() { int F() => G(); int G() => 2; return F(); } }")]
    [InlineData("EG0001", "class C { static int G<T>() => 1; int M() { int F() => G<int>(); int G<T>() => 2; return F(); } }")]
    [InlineData("EG0001", "using static Helpers; static class Helpers { public static int F() => 1; } " +
        "class C { int Other() => F(); int M() { int F() => 2; return F(); } }")]
    [InlineData("EG0003", "#region A // keep\nclass C {}\n#endregion")]
    [InlineData("EG0004", "class C { void M() { if (true)\n#if !DEBUG\nreturn;\n#else\nM();\n#endif\n} }")]
    [InlineData("EG0005", "namespace A {} namespace B {}")]
    [InlineData("EG0119", "class C { int M() => 1; int N(C other) => other.M(); }")]
    [InlineData("EG0341", "class C { bool More(int i) => true; int Next() => 0; void M() { while (More(Next())) {} } }")]
    [InlineData("EG0341", "partial class C { partial void Consume(int x); int count; " +
        "int Compute() => ++count; void M() { Consume(Compute()); } }")]
    [InlineData("EG0128", "class C { private int x, _x; }")]
    [InlineData("EG0124", "class C { void M() { var ctx = 1; { var context = 2; } } }")]
    [InlineData("EG0131", "class var {} class C { void M() { int number = 1; } }")]
    [InlineData("EG0132", "class C { object[] P { get; } = new string[] { }; }")]
    [InlineData("EG0139", "class C { int M(double x) { if (x == double.NaN) return 1; " +
        "else if (x == 0) return 2; else return 3; } }")]
    [InlineData("EG0139", "class C { int M(float x) { if (x == 0) return 1; " +
        "else if (x == float.NaN) return 2; else return 3; } }")]
    [InlineData("EG0139", "class C { int M(object x) { if (x == null) return 1; " +
        "else if (x == \"a\") return 2; else return 3; } }")]
    [InlineData("EG0139", "class C { object M(int x) { if (x == 1) return 1; " +
        "else if (x == 2) return 2.5; else return 0; } }")]
    [InlineData("EG0139", "class C { double M(int x) { if (x == 1) return 1.0; " +
        "else if (x == 2) return 2.5; else return 0; } }")]
    [InlineData("EG0141", "using System.Linq; class C { object M(int[] xs) => xs.Where(x => x == 1 || x == 5); }")]
    [InlineData("EG0140", "class C { public static bool operator ==(C a, C b) => false;" +
        "public static bool operator !=(C a, C b) => true; void M(C x) { if (null == x) {} } }")]
    [InlineData("EG0106", "class AModel { public int X { get; set; } void Set() { X = 1; } }")]
    [InlineData("EG0183", "class C { string X => \"\"; string M() => X == null ? \"none\" : X; }")]
    [InlineData("EG0184", "#nullable enable\nclass C { string F(string? value) => value!; }")]
    [InlineData("EG0188", TokenImport + "class C { private void M(CancellationToken token = default) { M(); } }")]
    [InlineData("EG0192", "class C { int CreateDbContext() => 0; void M() { var x = CreateDbContext(); } }")]
    [InlineData("EG0192", ContextFactory + "object M() { var ctx = CreateDbContext(); var result = ctx; return result; } }")]
    [InlineData("EG0192", ContextFactory + "MemoryStream saved; void M() { var ctx = CreateDbContext(); saved = ctx; } }")]
    [InlineData("EG0192", ContextFactory + "void Save(object x) {} void M() { var ctx = CreateDbContext(); Save(ctx); } }")]
    [InlineData("EG0192", ContextFactory + "System.Action M() { var ctx = CreateDbContext(); " +
        "System.Action later = () => ctx.Flush(); return later; } }")]
    [InlineData("EG0192", ContextFactory + "void M() { var ctx = CreateDbContext(); ctx.FlushAsync(); } }")]
    [InlineData("EG0192", TaskImport + "class C { Task<object> CreateDbContextAsync() => Task.FromResult(new object()); " +
        "void M() { var pending = CreateDbContextAsync(); } }")]
    [InlineData("EG0308", "class C {\n/// <summary>Unique</summary>\npublic void M() {} }")]
    [InlineData("EG0332", "class C { void M(object x) { if (x is string) { x = null; var s = (string)x; } } }")]
    [InlineData("EG0332", "class C { void M() { object x = \"a\"; System.Action change = () => x = 1; " +
        "if (x is string) { change(); var s = (string)x; } } }")]
    [InlineData("EG0332", "class C { void M(object x) { ref object alias = ref x; " +
        "if (x is string) { alias = 1; var s = (string)x; } } }")]
    [InlineData("EG0332", "class C { void M(ref object x, ref object y) { if (x is string) { y = 1; var s = (string)x; } } }")]
    [InlineData("EG0332", "class C { void M(object x) { ref object alias = ref x; " +
        "if (alias is string) { x = 1; var s = (string)alias; } } }")]
    [InlineData("EG0316", "class C { void M(int x, /* keep */ int y\n) {} }")]
    [InlineData("EG0323", "class C { int A { get; } = 1; private int _x = 2; }")]
    [InlineData("EG0340", "class C { void M(params bool[] args) { M(true); } }")]
    public async Task Register_UnsupportedShape_OffersNothing(string id, string source)
    {
        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var actions = await ActionsAsync(document, id);

        Assert.Empty(actions);
    }

    [Fact]
    public async Task LiftFunction_StaticImportInAnotherPartialDeclaration_OffersNothing()
    {
        using var workspace = new AdhocWorkspace();
        var first = CreateDocument(workspace, "partial class C { int M() { int F() => 2; return F(); } }");
        var other = first.Project.AddDocument("Other.cs",
            "using static Helpers; static class Helpers { public static int F() => 1; } partial class C { int Other() => F(); }");

        var actions = await ActionsAsync(other.Project.GetDocument(first.Id)!, "EG0001");
        Assert.Empty(actions);
    }

    [Fact]
    public async Task RenameProperty_AcrossFiles_UpdatesBoundReferencesOnly()
    {
        using var workspace = new AdhocWorkspace();
        var original = CreateDocument(workspace, "class C { public int UserID { get; } }");
        var other = original.Project.AddDocument("Caller.cs",
            "class Caller { int Read(C value) => value.UserID; string Text => \"UserID\"; }");
        var document = other.Project.GetDocument(original.Id)!;
        var actions = await ActionsAsync(document, "EG0129");
        var action = Assert.Single(actions);
        var operations = await action.GetOperationsAsync(CancellationToken.None);
        var solution = Assert.Single(operations.OfType<ApplyChangesOperation>()).ChangedSolution;
        var caller = (await solution.GetDocument(other.Id)!.GetTextAsync()).ToString();
        Assert.Contains("value.UserId", caller);
        Assert.Contains("\"UserID\"", caller);
        var diagnostics = await DiagnosticsAsync(solution.GetDocument(document.Id)!);
        Assert.DoesNotContain(diagnostics, d => d.Id == "EG0129");
    }

    [Fact]
    public async Task Register_StaleDocument_OffersNothing()
    {
        using var workspace = new AdhocWorkspace();
        var before = CreateDocument(workspace, "class C { void M() { if (true) M(); } }");
        var diagnostics = await DiagnosticsAsync(before);
        var diagnostic = Assert.Single(diagnostics, d => d.Id == "EG0004");
        var after = before.WithText(SourceText.From("class C { void M() { if (true) { M(); } } }"));
        var context = new CodeFixContext(after, diagnostic, (_, _) => Assert.Fail("Stale fix"), CancellationToken.None);
        await new LayoutFixProvider().RegisterCodeFixesAsync(context);
    }

    private static Document CreateDocument(AdhocWorkspace workspace, string source)
    {
        var project = workspace.AddProject("Example", LanguageNames.CSharp)
            .WithDefaultNamespace("Example")
            .WithCompilationOptions(new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary))
            .WithMetadataReferences(AnalyzerTests.References);

        return project.AddDocument("C.cs", SourceText.From(source), filePath: "C.cs");
    }

    private static async Task<List<CodeAction>> ActionsAsync(Document document, string id)
    {
        var diagnostic = (await DiagnosticsAsync(document)).First(d => d.Id == id);
        CodeFixProvider[] providers = [new LayoutFixProvider(), new ReviewFixProvider()];
        var provider = Assert.Single(providers, p => p.FixableDiagnosticIds.Contains(id));
        var actions = new List<CodeAction>();
        var context = new CodeFixContext(document, diagnostic, (action, _) => actions.Add(action), CancellationToken.None);
        await provider.RegisterCodeFixesAsync(context);

        return actions;
    }

    private static async Task<ImmutableArray<Diagnostic>> DiagnosticsAsync(Document document)
    {
        var compilation = (await document.Project.GetCompilationAsync())!;
        Assert.DoesNotContain(compilation.GetDiagnostics(), d => d.Severity == DiagnosticSeverity.Error);

        return await compilation.WithAnalyzers([new EastGuardAnalyzer()]).GetAnalyzerDiagnosticsAsync();
    }
}
