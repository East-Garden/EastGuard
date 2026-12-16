using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace EastGuard.Analysis.Rules;

internal static class FormattingCheck
{
    public static SyntaxToken? FindTrailingComma(SyntaxNode node)
    {
        if (node.ContainsDirectives)
        {
            return null;
        }

        // Only a separator owned by the initializer can be its trailing comma.
        var last = node switch
        {
            InitializerExpressionSyntax initializer when initializer.Expressions.Count > 0 =>
                initializer.Expressions.GetWithSeparators().Last(),
            CollectionExpressionSyntax collection when collection.Elements.Count > 0 =>
                collection.Elements.GetWithSeparators().Last(),
            AnonymousObjectCreationExpressionSyntax anonymous when anonymous.Initializers.Count > 0 =>
                anonymous.Initializers.GetWithSeparators().Last(),
            _ => default
        };

        return last.IsKind(SyntaxKind.CommaToken) ? last.AsToken() : null;
    }

    public static void CheckReturns(BlockSyntax block, SourceText text, List<Observation> observations)
    {
        var statements = block.Statements;

        for (var index = 1; index < statements.Count; index++)
        {
            if (statements[index] is not ReturnStatementSyntax statement)
            {
                continue;
            }

            var previous = statements[index - 1];

            // Comments and directives may introduce a separate logical group. Leave them to review.
            var gap = TextSpan.FromBounds(previous.Span.End, statement.SpanStart);
            var first = text.Lines.GetLinePosition(gap.Start);
            var last = text.Lines.GetLinePosition(gap.End);

            if (last.Line - first.Line > 1 || !string.IsNullOrWhiteSpace(text.ToString(gap)))
            {
                continue;
            }

            var keyword = statement.ReturnKeyword;
            observations.Add(new Observation("EG0010", keyword.SpanStart, keyword.Span.Length));
        }
    }
}
