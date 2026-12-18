using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace EastGuard.CodeFixes;

internal sealed partial class FixSite
{
    public async Task RegisterLayoutAsync()
    {
        var (title, changed) = Layout();

        if (changed == null || await changed.GetSyntaxRootAsync(Cancellation) is not { ContainsDiagnostics: false } updated)
        {
            return;
        }

        // Even whitespace can change tokenization, e.g. inside interpolated strings.
        if (_diagnostic.Id is "EG0004" or "EG0005" or "EG0009" || SyntaxFactory.AreEquivalent(_root, updated))
        {
            Offer(title, changed);
        }
    }

    private (string Title, Document? Edit) Layout()
    {
        switch (_diagnostic.Id)
        {
            case "EG0003":
                return ("Remove paired region directives", RemoveRegion());
            case "EG0004":
                return ("Add braces", AddBraces());
            case "EG0005" when _token.Parent is NamespaceDeclarationSyntax ns:
                return ("Use a file-scoped namespace", FileScope(ns));
            case "EG0006":
                return ("Wrap the long line", WrapLine());
            case "EG0008" when _token.Parent?.Parent is MemberAccessExpressionSyntax access:
                return ("Put LINQ calls on separate lines", WrapChain(access));
            case "EG0009" when _token.IsKind(SyntaxKind.CommaToken):
                return ("Remove trailing comma", Change(new TextChange(Span, "")));
            case "EG0010" or "EG0320":
                return ("Insert a blank line", BlankLine());
            case "EG0264" or "EG0306":
                return ("Replace phase label with whitespace", RemoveLabel());
            case "EG0313" when _token.Parent is BlockSyntax block:
                return ("Place braces on separate lines", Braces(block.OpenBraceToken, block.CloseBraceToken));
            case "EG0313" when _token.Parent is BaseTypeDeclarationSyntax type:
                return ("Place braces on separate lines", Braces(type.OpenBraceToken, type.CloseBraceToken));
            case "EG0314":
                return ("Correct statement indentation", IndentStatement());
            case "EG0316" when _token.Parent is ParameterListSyntax parameters:
                return ("Place each parameter on a separate line", WrapList(parameters, parameters.Parameters));
            case "EG0317" when _token.Parent is ArgumentListSyntax arguments:
                return ("Place each argument on a separate line", WrapList(arguments, arguments.Arguments));
            case "EG0318" when _token.Parent is InitializerExpressionSyntax initializer:
                return ("Place each assignment on a separate line", WrapList(initializer, initializer.Expressions));
            case "EG0322" when _token.Parent is PropertyDeclarationSyntax property:
                var last = property.AttributeLists.Last().GetLastToken();
                var gap = Gap(last, last.GetNextToken());

                if (White(gap))
                {
                    return ("Remove blank lines after attributes", Change(new TextChange(gap, _newline + Indent(last.SpanStart))));
                }

                break;
        }

        return ("", null);
    }

    private Document? RemoveRegion()
    {
        if (_root.FindTrivia(Span.Start).GetStructure() is not RegionDirectiveTriviaSyntax region ||
            region.GetRelatedDirectives().LastOrDefault() is not EndRegionDirectiveTriviaSyntax end)
        {
            return null;
        }

        // Do not discard comments attached to either directive.
        var lines = new[] { Line(region.SpanStart), Line(end.SpanStart) };

        if (lines.Any(l => l.ToString().Contains("//") || l.ToString().Contains("/*")))
        {
            return null;
        }

        return Change(lines.Select(l => new TextChange(l.SpanIncludingLineBreak, ""))
            .ToArray());
    }

    private Document? RemoveLabel()
    {
        var line = Line(Span.Start);

        if (line.End < Span.End || !White(TextSpan.FromBounds(line.Start, Span.Start)) ||
            !White(TextSpan.FromBounds(Span.End, line.End)))
        {
            return null;
        }

        var previous = _root.FindTrivia(Span.Start).Token.GetPreviousToken();
        var removeLine = previous.IsKind(SyntaxKind.OpenBraceToken) ||
            line.LineNumber > 0 && string.IsNullOrWhiteSpace(_text.Lines[line.LineNumber - 1].ToString());

        return Change(new TextChange(removeLine ? line.SpanIncludingLineBreak : line.Span, ""));
    }

    private Document? AddBraces()
    {
        var body = _token.Parent switch
        {
            IfStatementSyntax branch => branch.Statement,
            ElseClauseSyntax alternative => alternative.Statement,
            ForStatementSyntax loop => loop.Statement,
            CommonForEachStatementSyntax loop => loop.Statement,
            WhileStatementSyntax loop => loop.Statement,
            DoStatementSyntax loop => loop.Statement,
            _ => null
        };

        if (body is null or BlockSyntax || body.ContainsDirectives)
        {
            return null;
        }

        var indent = Indent(_token.SpanStart);
        var before = body.GetFirstToken().GetPreviousToken();
        var after = body.GetLastToken().GetNextToken();
        var gap = Gap(before, body.GetFirstToken());
        var opening = _newline + indent + "{";

        if (!White(gap))
        {
            // Keep comments between the condition and statement inside the block.
            gap = new TextSpan(before.Span.End, 0);
        }
        else
        {
            opening += _newline + indent + _unit;
        }

        var closing = _newline + indent + "}";
        var end = body.Span.End;
        var comment = body.GetTrailingTrivia().LastOrDefault(t =>
            t.IsKind(SyntaxKind.SingleLineCommentTrivia) || t.IsKind(SyntaxKind.MultiLineCommentTrivia));

        if (comment != default)
        {
            // Leave an end-of-line explanation attached to its statement.
            end = comment.Span.End;
        }

        if (after.IsKind(SyntaxKind.ElseKeyword) || after.IsKind(SyntaxKind.WhileKeyword))
        {
            var trailingGap = Gap(body.GetLastToken(), after);

            if (Line(end).LineNumber == Line(after.SpanStart).LineNumber && White(trailingGap))
            {
                return Change(new TextChange(gap, opening),
                    new TextChange(trailingGap, closing + _newline + indent));
            }
        }

        return Change(new TextChange(gap, opening), new TextChange(new TextSpan(end, 0), closing));
    }

    private Document? FileScope(NamespaceDeclarationSyntax ns)
    {
        var nameGap = Gap(ns.Name.GetLastToken(), ns.OpenBraceToken);

        if (_root.Members.Count != 1 || ns.Parent != _root || ns.Members.Any(m => m is BaseNamespaceDeclarationSyntax) ||
            ns.ContainsDirectives || !White(nameGap) ||
            ns.SemicolonToken != default)
        {
            return null;
        }

        var start = TextSpan.FromBounds(ns.Name.Span.End, ns.OpenBraceToken.Span.End);
        var close = ns.CloseBraceToken;
        var line = Line(close.SpanStart);
        var end = White(TextSpan.FromBounds(line.Start, close.SpanStart)) && White(TextSpan.FromBounds(close.Span.End, line.End))
            ? line.SpanIncludingLineBreak
            : close.Span;
        var edits = new List<TextChange> { new(start, ";") };
        var first = ns.OpenBraceToken.GetNextToken();

        var memberGap = Gap(ns.OpenBraceToken, first);

        if (first != close && White(memberGap))
        {
            edits.Add(new TextChange(memberGap, _newline + _newline));
        }

        // Only unindent leading whitespace trivia, never the contents of multiline tokens.
        foreach (var trivia in ns.DescendantTrivia())
        {
            if (trivia.SpanStart >= first.SpanStart && trivia.Span.End <= end.Start &&
                trivia.IsKind(SyntaxKind.WhitespaceTrivia) && Line(trivia.SpanStart).Start == trivia.SpanStart &&
                trivia.ToString().StartsWith(_unit, StringComparison.Ordinal))
            {
                edits.Add(new TextChange(new TextSpan(trivia.SpanStart, _unit.Length), ""));
            }
        }

        edits.Add(new TextChange(end, ""));

        return Change(edits.ToArray());
    }

    private Document? BlankLine()
    {
        var statement = _token.Parent?.AncestorsAndSelf().OfType<StatementSyntax>()
            .FirstOrDefault(s => s.Parent is BlockSyntax && s.SpanStart == Span.Start);
        var gap = Gap(_token.GetPreviousToken(), _token);

        if (statement?.Parent is not BlockSyntax block || !White(gap))
        {
            return null;
        }

        var indent = Line(gap.Start).LineNumber == Line(gap.End).LineNumber
            ? Indent(block.SpanStart) + _unit
            : Indent(gap.End);

        return Change(new TextChange(gap, _newline + _newline + indent));
    }

    private Document? IndentStatement()
    {
        var statement = _token.Parent?.AncestorsAndSelf().OfType<StatementSyntax>()
            .FirstOrDefault(s => s.Parent is BlockSyntax && s.SpanStart == Span.Start);
        var prefix = TextSpan.FromBounds(Line(Span.Start).Start, Span.Start);

        if (statement?.Parent is not BlockSyntax block || !White(prefix))
        {
            return null;
        }

        var indent = Indent(block.OpenBraceToken.SpanStart) + _unit;

        return _text.ToString(prefix) == indent ? null : Change(new TextChange(prefix, indent));
    }

    private Document? Braces(SyntaxToken open, SyntaxToken close)
    {
        var indent = Indent(open.Parent?.Parent is MemberDeclarationSyntax member && open.Parent is BlockSyntax
            ? member.SpanStart
            : open.GetPreviousToken().SpanStart);
        var edits = new List<TextChange>();
        var next = open.GetNextToken();

        foreach (var token in new[] { open, next, close }.Distinct())
        {
            var gap = Gap(token.GetPreviousToken(), token);

            if (Line(gap.Start).LineNumber != Line(gap.End).LineNumber)
            {
                continue;
            }

            if (!White(gap))
            {
                return null;
            }

            edits.Add(new TextChange(gap, _newline + indent + (token == next && next != close ? _unit : "")));
        }

        return edits.Count == 0 ? null : Change(edits.ToArray());
    }

    private Document? WrapList<T>(SyntaxNode list, SeparatedSyntaxList<T> items) where T : SyntaxNode
    {
        var indent = Indent(list.SpanStart);
        var edits = new List<TextChange>();

        if (list is InitializerExpressionSyntax && list.Parent is BaseObjectCreationExpressionSyntax)
        {
            var gap = Gap(list.GetFirstToken().GetPreviousToken(), list.GetFirstToken());
            edits.Add(new TextChange(gap, _newline + indent));
        }

        foreach (var item in items)
        {
            var first = item.GetFirstToken();
            var itemGap = Gap(first.GetPreviousToken(), first);
            edits.Add(new TextChange(itemGap, _newline + indent + _unit));
        }

        var close = list.GetLastToken();
        var closingGap = Gap(close.GetPreviousToken(), close);
        edits.Add(new TextChange(closingGap, list is InitializerExpressionSyntax
            ? _newline + indent
            : ""));

        return edits.All(e => White(e.Span)) ? Change(edits.ToArray()) : null;
    }

    private Document? WrapChain(MemberAccessExpressionSyntax access)
    {
        var edits = new List<TextChange>();
        var line = Line(access.SpanStart);
        var indent = Indent(line.Start) + _unit;

        while (true)
        {
            var gap = Gap(access.Expression.GetLastToken(), access.OperatorToken);

            if (!White(gap) || Line(gap.Start).LineNumber != Line(gap.End).LineNumber)
            {
                break;
            }

            edits.Add(new TextChange(gap, _newline + indent));

            if (access.Expression is not InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax previous })
            {
                break;
            }

            access = previous;
        }

        return edits.Count > 0 ? Change(edits.ToArray()) : null;
    }

    private Document? WrapLine()
    {
        var line = Line(Span.Start);
        var indent = Indent(line.Start) + _unit;
        var edits = new List<TextChange>();
        var start = line.Start;
        var available = 120;

        // Only break at syntax boundaries. Never split a token or a comment.
        var gaps = _root.DescendantTokens(line.Span)
            .Where(t => t.IsKind(SyntaxKind.CommaToken) || t.IsKind(SyntaxKind.EqualsToken) ||
                t.Parent is BinaryExpressionSyntax binary && binary.OperatorToken == t ||
                t.IsKind(SyntaxKind.DotToken) && t.Parent is MemberAccessExpressionSyntax)
            .Select(t => t.IsKind(SyntaxKind.DotToken) ? Gap(t.GetPreviousToken(), t) : Gap(t, t.GetNextToken()))
            .Where(g => line.Span.Contains(g) && White(g))
            .ToArray();

        while (line.End - start > available)
        {
            var gap = gaps.LastOrDefault(g => g.Start > start && g.Start <= start + available);

            if (gap == default)
            {
                return null;
            }

            edits.Add(new TextChange(gap, _newline + indent));
            start = gap.End;
            available = 120 - indent.Length;
        }

        return Change(edits.ToArray());
    }
}
