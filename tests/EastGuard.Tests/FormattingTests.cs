using EastGuard.Analysis.Rules;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace EastGuard.Tests;

public sealed class FormattingTests
{
    [Theory]
    [InlineData("new Item { Name = value, }")]
    [InlineData("new[] { 1, 2, /* comment */ }")]
    [InlineData("new List<int> { 1, 2, }")]
    [InlineData("new Dictionary<int, int> { { 1, 2 }, }")]
    [InlineData("new { First = 1, Second = 2, }")]
    [InlineData("item with { Name = value, }")]
    [InlineData("[1, 2,]")]
    [InlineData("[.. source,]")]
    public void Analyze_InitializerWithTrailingComma_ReportsSeparator(string expression)
    {
        var source = $"var data = {expression};";

        var findings = Analyze(source);

        Assert.Equal(new Observation("EG0009", source.LastIndexOf(','), 1), Assert.Single(findings));
    }

    [Theory]
    [InlineData("var a = new[] { 1, 2 };")]
    [InlineData("var a = new { X = 1, Y = 2 };")]
    [InlineData("int[] a = [];")]
    [InlineData("var text = \",}\";")]
    [InlineData("var number = value switch { 0 => 2, _ => 0, };")]
    [InlineData("var a = new[] { 1,\n#if EXTRA\n2,\n#endif\n};")]
    [InlineData("var a = new[] { 1, ;")]
    public void Analyze_OtherCommaOrUncertainSyntax_SkipsInitializer(string source)
    {
        var findings = Analyze(source);

        Assert.Empty(findings);
    }

    [Fact]
    public void Analyze_SwitchSectionWithBraces_RequiresBlankLineBeforeReturn()
    {
        const string source = """
            switch (state)
            {
                case 1:
                {
                    ConfirmSave();
                    return;
                }
            }
            """;

        var findings = Analyze(source);

        Assert.Equal("EG0010", Assert.Single(findings).Id);
    }

    [Theory]
    [InlineData("case 1: ConfirmSave(); return;")]
    [InlineData("case 1: case 2: ConfirmSave();\nreturn;")]
    [InlineData("case 1: return;")]
    [InlineData("default: { return; }")]
    [InlineData("default: { ConfirmSave();\n\nreturn; }")]
    public void Analyze_UnbracedSectionOrValidBlock_DoesNotReportReturn(string section)
    {
        var source = $"switch (state) {{ {section} }}";

        var findings = Analyze(source);

        Assert.Empty(findings);
    }

    [Fact]
    public void Analyze_NestedInitializers_ReportsEachTrailingCommaOnce()
    {
        const string source = "var x = new[] { new Item { Name = value, }, };";

        var findings = Analyze(source);

        Assert.Equal(["EG0009", "EG0009"], findings.Select(f => f.Id));
    }

    [Theory]
    [InlineData("Run(); return;")]
    [InlineData("Run();\n    return;")]
    [InlineData("Run();\r\nreturn;")]
    [InlineData("if (ready) { Run(); }\nreturn;")]
    public void Analyze_ReturnDirectlyAfterStatement_ReportsKeyword(string body)
    {
        var source = $"namespace Example; class C {{ void M() {{ {body} }} }}";

        var findings = Analyze(source);

        var offset = source.IndexOf("return", StringComparison.Ordinal);
        Assert.Equal(new Observation("EG0010", offset, 6), Assert.Single(findings));
    }

    [Theory]
    [InlineData("return;")]
    [InlineData("Run();\n\nreturn;")]
    [InlineData("Run();\r\n  \r\nreturn;")]
    [InlineData("if (ready) { return; }")]
    [InlineData("Run();\n// End of processing\nreturn;")]
    [InlineData("Run();\n#if true\nreturn;\n#endif\n")]
    [InlineData("Run();\nreturn")]
    public void Analyze_SeparateOrUncertainReturn_DoesNotReport(string body)
    {
        var source = $"namespace Example; class C {{ void M() {{ {body} }} }}";

        var findings = Analyze(source);

        Assert.Empty(findings);
    }

    private static IReadOnlyList<Observation> Analyze(string source)
    {
        var text = SourceText.From(source);
        var root = CSharpSyntaxTree.ParseText(text).GetCompilationUnitRoot();

        return SyntaxChecks.Analyze(root, text, CancellationToken.None);
    }
}
