using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace EastGuard.Analysis.Rules;

public static partial class ReviewChecks
{
    private static void CheckLayout(SyntaxNode node, List<Observation> results)
    {
        switch (node)
        {
            case BlockSyntax block:
                if (Misplaced(block.OpenBraceToken, block.CloseBraceToken))
                {
                    Add(results, "EG0313", block.OpenBraceToken);
                }

                CheckSpacing(block, results);

                break;
            case ParameterListSyntax parameters:
                if (parameters.Parent is BaseMethodDeclarationSyntax && WrappedTogether(parameters, parameters.Parameters))
                {
                    Add(results, "EG0316", parameters.OpenParenToken);
                }

                break;
            case ArgumentListSyntax arguments:
                if (Multiline(arguments) && Together(arguments.Arguments))
                {
                    Add(results, "EG0317", arguments.OpenParenToken);
                }

                break;
            case InitializerExpressionSyntax initializer:
                if (initializer.IsKind(SyntaxKind.ObjectInitializerExpression) && Together(initializer.Expressions))
                {
                    Add(results, "EG0318", initializer.OpenBraceToken);
                }

                break;
            case BaseTypeDeclarationSyntax declaration when Misplaced(declaration.OpenBraceToken, declaration.CloseBraceToken):
                Add(results, "EG0313", declaration.OpenBraceToken);

                if (declaration is ClassDeclarationSyntax misplaced)
                {
                    CheckOrder(misplaced, results);
                }

                break;
            case ClassDeclarationSyntax type:
                CheckOrder(type, results);
                break;
            case CompilationUnitSyntax unit:
                if (unit.DescendantNodes(n => n is BaseNamespaceDeclarationSyntax or CompilationUnitSyntax)
                    .Count(n => n is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax) > 1)
                {
                    Add(results, "EG0328", unit.GetFirstToken());
                }

                break;
            case UsingDirectiveSyntax directive:
                if (directive.GlobalKeyword != default && directive.Name?.ToString() != "Xunit")
                {
                    Add(results, "EG0327", directive.UsingKeyword);
                }

                break;
            case PropertyDeclarationSyntax property:
                if (property.AttributeLists.LastOrDefault() is { } attributes &&
                    Line(attributes.GetLastToken().GetNextToken()) > Line(attributes.GetLastToken()) + 1)
                {
                    Add(results, "EG0322", property.Identifier);
                }

                break;
        }
    }

    private static void CheckOrder(ClassDeclarationSyntax type, List<Observation> results)
    {
        if (OutOfOrder(type))
        {
            Add(results, "EG0323", type.Identifier);
        }

        if (type.Members.OfType<MethodDeclarationSyntax>()
            .SkipWhile(m => !m.Modifiers.Any(SyntaxKind.PrivateKeyword))
            .Any(m => m.Modifiers.Any(SyntaxKind.PublicKeyword)))
        {
            Add(results, "EG0324", type.Identifier);
        }

        if (PropertyOrder(type))
        {
            Add(results, "EG0330", type.Identifier);
        }
    }

    private static int Line(SyntaxToken token)
    {
        return token.GetLocation().GetLineSpan().StartLinePosition.Line;
    }

    private static bool Multiline(SyntaxNode node)
    {
        return Line(node.GetFirstToken()) != Line(node.GetLastToken());
    }

    private static bool Misplaced(SyntaxToken open, SyntaxToken close)
    {
        return open.RawKind != 0 && close.RawKind != 0 && Line(open) != Line(close) &&
            (open.GetPreviousToken() is { RawKind: > 0 } previous && Line(previous) == Line(open) ||
             Line(close.GetPreviousToken()) == Line(close));
    }

    private static bool Together<T>(SeparatedSyntaxList<T> items) where T : SyntaxNode
    {
        return items.Skip(1)
            .Any(i => Line(i.GetFirstToken()) == Line(i.GetFirstToken().GetPreviousToken()));
    }

    private static bool WrappedTogether(ParameterListSyntax list, SeparatedSyntaxList<ParameterSyntax> items)
    {
        return Multiline(list) && items.Count > 0 &&
            (Line(list.OpenParenToken) == Line(items[0].GetFirstToken()) || Together(items) ||
             Line(list.CloseParenToken) != Line(items.Last().GetLastToken()));
    }

    private static bool Control(StatementSyntax s)
    {
        return s is IfStatementSyntax or ForStatementSyntax or CommonForEachStatementSyntax or WhileStatementSyntax
            or DoStatementSyntax or SwitchStatementSyntax or TryStatementSyntax or LockStatementSyntax or UsingStatementSyntax;
    }

    private static void CheckSpacing(BlockSyntax block, List<Observation> results)
    {
        for (var i = 1; i < block.Statements.Count; i++)
        {
            var a = block.Statements[i - 1];
            var b = block.Statements[i];

            if ((Control(a) || Control(b)) && b is not ReturnStatementSyntax &&
                !b.ContainsDirectives && Line(b.GetFirstToken()) <= Line(a.GetLastToken()) + 1 &&
                string.IsNullOrWhiteSpace(a.GetTrailingTrivia().ToFullString()) &&
                string.IsNullOrWhiteSpace(b.GetLeadingTrivia().ToFullString()))
            {
                Add(results, "EG0320", b.GetFirstToken());
            }
        }
    }

    private static bool OutOfOrder(ClassDeclarationSyntax type)
    {
        var previous = 0;

        foreach (var member in type.Members)
        {
            var rank = member switch
            {
                FieldDeclarationSyntax f when f.Modifiers.Any(SyntaxKind.ConstKeyword) => 1,
                FieldDeclarationSyntax f when f.Modifiers.Any(SyntaxKind.StaticKeyword) => 2,
                FieldDeclarationSyntax f when f.Modifiers.Any(SyntaxKind.PrivateKeyword) => 3,
                ConstructorDeclarationSyntax => 4,
                PropertyDeclarationSyntax => 5,
                MethodDeclarationSyntax m when m.Modifiers.Any(SyntaxKind.PublicKeyword) => 6,
                MethodDeclarationSyntax m when m.Modifiers.Any(SyntaxKind.InternalKeyword) => 7,
                MethodDeclarationSyntax m when m.Modifiers.Any(SyntaxKind.PrivateKeyword) => 8,
                BaseTypeDeclarationSyntax => 9,
                _ => 0
            };

            if (rank > 0 && rank < previous)
            {
                return true;
            }

            previous = Math.Max(rank, previous);
        }

        return false;
    }

    private static bool PropertyOrder(ClassDeclarationSyntax type)
    {
        var properties = type.Members.OfType<PropertyDeclarationSyntax>();

        return properties.Skip(1)
            .Any(p => p.Identifier.ValueText == "Id") ||
            properties.SkipWhile(p => p.ExpressionBody == null)
                .Any(p => p.ExpressionBody == null);
    }
}
