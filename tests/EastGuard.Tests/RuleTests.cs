using EastGuard.Analysis.Rules;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace EastGuard.Tests;

public sealed class RuleTests
{
    [Theory]
    [InlineData("int Read() => 1;")]
    [InlineData("static int Read() { return 1; }")]
    [InlineData("void Read<T>(T value) { }")]
    public void Analyze_LocalFunction_ReportsIdentifier(string function)
    {
        var source = $"namespace Tests; class C {{ void Run() {{ {function} }} }}";

        var result = Analyze(source);

        var start = source.IndexOf("Read", StringComparison.Ordinal);
        Assert.Equal(new Observation("EG0001", start, 4), Assert.Single(result));
    }

    [Fact]
    public void Analyze_TopLevelLocalFunction_ReportsFunctionOnly()
    {
        const string source = "static void Run() { }\nRun();";

        var result = Analyze(source);

        Assert.Equal("EG0001", Assert.Single(result).Id);
    }

    [Fact]
    public void Analyze_MethodLambdaAndText_ProducesNoLocalFunctionOrRegionReports()
    {
        const string source = """
            namespace Tests;
            class C
            {
                // #region void Run() { }
                private static void Run()
                {
                    System.Func<string> read = () => "#region int Read() => 1;";
                }
            }
            """;

        var result = Analyze(source);

        Assert.Empty(result);
    }

    [Theory]
    [InlineData("void Run() { }", "Run")]
    [InlineData("int Get(int n = 0) => n;", "Get")]
    [InlineData("private static int Read() => 1;", "Read")]
    [InlineData("int Number => 1;", "Number")]
    [InlineData("int Number { get => 1; set { } }", "Number")]
    [InlineData("int this[int i] => i;", "this")]
    [InlineData("int this[int i] { get { return i; } }", "this")]
    [InlineData("event System.Action Changed { add { } remove { } }", "Changed")]
    [InlineData("static I() { }", "I")]
    [InlineData("static virtual int operator +(I a, I b) => 0;", "+")]
    [InlineData("static virtual explicit operator int(I value) => 0;", "operator")]
    public void Analyze_ImplementedInterfaceMember_ReportsOnce(string member, string expectedToken)
    {
        var source = $"namespace Tests; interface I {{ {member} }}";

        var result = Analyze(source);

        var observation = Assert.Single(result);
        Assert.Equal("EG0002", observation.Id);
        Assert.Equal(expectedToken, source.Substring(observation.Start, observation.Length));
    }

    [Theory]
    [InlineData("void Run(int n = 1);")]
    [InlineData("int Number { get; set; }")]
    [InlineData("int this[int i] { get; }")]
    [InlineData("event System.Action Changed;")]
    [InlineData("static abstract void Run();")]
    [InlineData("class Nested { public int Get() => 1; }")]
    public void Analyze_ContractOrNestedClass_ProducesNoInterfaceReports(string member)
    {
        var source = $"namespace Tests; interface I {{ {member} }} class C {{ public void Run() {{ }} }}";

        var result = Analyze(source);

        Assert.Empty(result);
    }

    [Fact]
    public void Analyze_NestedRegions_ReportsEachOpeningDirectiveOnce()
    {
        const string source = "#region outer\n#region inner\n#endregion\n#endregion";

        var result = Analyze(source);

        Assert.Equal(["EG0003", "EG0003"], result.Select(o => o.Id));
        Assert.Equal(0, result[0].Start);
        Assert.Equal("#region".Length, result[0].Length);
        Assert.Equal(source.LastIndexOf("#region", StringComparison.Ordinal), result[1].Start);
    }

    [Fact]
    public void Analyze_ConditionalCompilation_ReportsOnlyActiveBranch()
    {
        const string source = """
            #if FEATURE
            #region Optional
            void Run() { }
            #endregion
            #else
            if (true) return;
            #endif
            """;
        var text = SourceText.From(source);
        var options = new CSharpParseOptions(preprocessorSymbols: ["FEATURE"]);
        var enabled = CSharpSyntaxTree.ParseText(text, options);

        var inactive = Analyze(source);
        var active = SyntaxChecks.Analyze(enabled.GetCompilationUnitRoot(), text, CancellationToken.None);

        Assert.Equal("EG0004", Assert.Single(inactive).Id);
        Assert.Equal(["EG0003", "EG0001"], active.Select(o => o.Id));
    }

    [Theory]
    [InlineData("if (true) return;", "if")]
    [InlineData("if (true) { } else throw new System.Exception();", "else")]
    [InlineData("if (true) { } else if (false) return;", "if")]
    [InlineData("for (;;) break;", "for")]
    [InlineData("foreach (var n in values) continue;", "foreach")]
    [InlineData("foreach (var (a, b) in pairs) break;", "foreach")]
    [InlineData("await foreach (var n in values) continue;", "foreach")]
    [InlineData("while (true) break;", "while")]
    [InlineData("do continue; while (false);", "do")]
    public void Analyze_UnbracedBranchOrLoop_ReportsKeyword(string source, string keyword)
    {
        var result = Analyze(source);

        var start = source.LastIndexOf(keyword, StringComparison.Ordinal);
        Assert.Equal(new Observation("EG0004", start, keyword.Length), Assert.Single(result));
    }

    [Fact]
    public void Analyze_BracedElseIfAndLoops_ProducesNoBraceReports()
    {
        const string source = """
            if (true) { } else if (false) { } else { }
            for (;;) { break; }
            while (true) { break; }
            do { } while (false);
            foreach (var n in values) { }
            using (resource) Work();
            lock (gate) Work();
            """;

        var result = Analyze(source);

        Assert.Empty(result);
    }

    [Fact]
    public void Analyze_NestedBranches_ReportsEachUnbracedBranch()
    {
        const string source = "if (true) if (false) return; else return;";

        var result = Analyze(source);

        Assert.Equal(["EG0004", "EG0004", "EG0004"], result.Select(o => o.Id));
    }

    [Fact]
    public void Analyze_MultipleBlockNamespaces_ReportsEachDeclaration()
    {
        const string source = "namespace A { class C { } }\nnamespace B { class C { } }";

        var result = Analyze(source);

        Assert.Equal(["EG0005", "EG0005"], result.Select(o => o.Id));
        Assert.Equal(0, result[0].Start);
        Assert.Equal(source.LastIndexOf("namespace", StringComparison.Ordinal), result[1].Start);
    }

    [Theory]
    [InlineData("namespace A; record C;")]
    [InlineData("global using System;")]
    [InlineData("[assembly: System.CLSCompliant(true)]")]
    [InlineData("System.Console.WriteLine(1);")]
    [InlineData("")]
    public void Analyze_FileScopedNamespaceOrFileWithoutTypes_ProducesNoNamespaceReports(string source)
    {
        var result = Analyze(source);

        Assert.Empty(result);
    }

    [Theory]
    [InlineData("class C { } class D { }")]
    [InlineData("enum C { A, B }")]
    [InlineData("delegate void C();")]
    [InlineData("return; record C;")]
    public void Analyze_GlobalTypes_ReportsFirstIdentifierOnly(string source)
    {
        var result = Analyze(source);

        Assert.Equal(new Observation("EG0007", source.IndexOf('C'), 1), Assert.Single(result));
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void Analyze_AtAndBeyondGuideline_ReportsOnlyExcessWithoutNewline(string newline)
    {
        var atLimit = "//" + new string('x', 118);
        var source = atLimit + newline + atLimit + "\u00e9\u00f1\u00fc" + newline;

        var result = Analyze(source);

        var start = 240 + newline.Length;
        Assert.Equal(new Observation("EG0006", start, 3), Assert.Single(result));
    }

    [Fact]
    public void Analyze_LongString_UsesPhysicalUtf16Positions()
    {
        var source = "var message = \"" + new string('x', 103) + "📌\";";

        var result = Analyze(source);

        Assert.Equal(new Observation("EG0006", 120, 2), Assert.Single(result));
    }

    [Fact]
    public void Analyze_CombinedRules_ReportsInSourceOrder()
    {
        const string source = """
            namespace A
            {
                #region Test
                interface I
                {
                    void Run()
                    {
                        static void Read() { }
                        if (true) Read();
                    }
                }
                #endregion
            }
            """;

        var result = Analyze(source);

        Assert.Equal(["EG0005", "EG0003", "EG0002", "EG0001", "EG0004"], result.Select(o => o.Id));
    }

    [Theory]
    [InlineData("if (true)")]
    [InlineData("namespace A; interface I { int Get() => ; }")]
    [InlineData("void Missing(")]
    [InlineData("namespace {")]
    public void Analyze_MalformedNodes_ProducesNoSpeculativeReports(string source)
    {
        var text = SourceText.From(source);
        var tree = CSharpSyntaxTree.ParseText(text);
        Assert.NotEmpty(tree.GetDiagnostics());

        var result = SyntaxChecks.Analyze(tree.GetCompilationUnitRoot(), text, CancellationToken.None);

        Assert.Empty(result);
    }

    [Fact]
    public void Analyze_CanceledBeforeStart_ThrowsEvenForEmptySource()
    {
        var text = SourceText.From("");
        var tree = CSharpSyntaxTree.ParseText(text);
        var root = tree.GetCompilationUnitRoot();
        var cancellationToken = new CancellationToken(canceled: true);

        Assert.Throws<OperationCanceledException>(() => SyntaxChecks.Analyze(root, text, cancellationToken));
    }

    private static IReadOnlyList<Observation> Analyze(string source)
    {
        var text = SourceText.From(source);
        var tree = CSharpSyntaxTree.ParseText(text);
        Assert.Empty(tree.GetDiagnostics());

        return SyntaxChecks.Analyze(tree.GetCompilationUnitRoot(), text, CancellationToken.None);
    }
}
