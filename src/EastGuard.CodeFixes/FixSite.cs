using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace EastGuard.CodeFixes;

internal sealed partial class FixSite
{
    private readonly CodeFixContext _context;
    private readonly Diagnostic _diagnostic;
    private readonly CompilationUnitSyntax _root;
    private readonly SourceText _text;
    private readonly SyntaxToken _token;
    private readonly string _unit;
    private readonly string _newline;

    private FixSite(CodeFixContext context, Diagnostic diagnostic, CompilationUnitSyntax root, SourceText text)
    {
        _context = context;
        _diagnostic = diagnostic;
        _root = root;
        _text = text;
        _token = root.FindToken(Span.Start);
        var options = Document.Project.AnalyzerOptions.AnalyzerConfigOptionsProvider.GetOptions(root.SyntaxTree);
        options.TryGetValue("indent_size", out var size);
        _unit = options.TryGetValue("indent_style", out var style) && style == "tab"
            ? "\t"
            : new string(' ', int.TryParse(size, out var width) && width is > 0 and <= 128 ? width : 4);
        var line = Line(Span.Start);

        if (line.End == line.EndIncludingLineBreak)
        {
            line = text.Lines[0];
        }

        _newline = line.End < line.EndIncludingLineBreak
            ? text.ToString(TextSpan.FromBounds(line.End, line.EndIncludingLineBreak))
            : "\n";
    }

    private Document Document => _context.Document;
    private CancellationToken Cancellation => _context.CancellationToken;
    private TextSpan Span => _diagnostic.Location.SourceSpan;

    public static async Task<FixSite?> CreateAsync(CodeFixContext context, Diagnostic diagnostic)
    {
        var document = context.Document;
        var cancellation = context.CancellationToken;

        if (await document.GetSyntaxRootAsync(cancellation) is not CompilationUnitSyntax root ||
            diagnostic.Location.SourceTree != root.SyntaxTree || root.ContainsDiagnostics)
        {
            return null;
        }

        var text = await document.GetTextAsync(cancellation);

        return new FixSite(context, diagnostic, root, text);
    }

    private void Offer(string title, Document changed)
    {
        var action = CodeAction.Create(title, _ => Task.FromResult(changed), _diagnostic.Id);
        _context.RegisterCodeFix(action, _diagnostic);
    }

    private Document Change(params TextChange[] edits) => Document.WithText(_text.WithChanges(edits));

    private Document Replace(SyntaxNode node, string replacement) => Change(new TextChange(node.Span, replacement));

    private TextLine Line(int position) => _text.Lines.GetLineFromPosition(position);

    private string Indent(int position)
    {
        var line = Line(position).ToString();

        return line.Substring(0, line.Length - line.TrimStart().Length);
    }

    private static TextSpan Gap(SyntaxToken left, SyntaxToken right) =>
        TextSpan.FromBounds(left.Span.End, right.SpanStart);

    private bool White(TextSpan span) => string.IsNullOrWhiteSpace(_text.ToString(span));

    private static bool Plain(SyntaxNode node) => !node.DescendantTrivia().Any(t =>
        !t.IsKind(SyntaxKind.WhitespaceTrivia) && !t.IsKind(SyntaxKind.EndOfLineTrivia) && node.Span.Contains(t.Span));
}
