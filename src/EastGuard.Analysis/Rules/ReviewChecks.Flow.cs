using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace EastGuard.Analysis.Rules;

public static partial class ReviewChecks
{
    private static void CheckFlow(SyntaxNode node, List<Observation> results)
    {
        switch (node)
        {
            case InvocationExpressionSyntax call:
                if (call.ArgumentList.Arguments.Select(a => a.Expression)
                    .OfType<MemberAccessExpressionSyntax>()
                    .GroupBy(a => a.Expression.ToString())
                    .Any(g => g.Count() > 1))
                {
                    Add(results, "EG0118", call.GetFirstToken());
                }

                if (call.ArgumentList.Arguments.Any(a => a.Expression is InvocationExpressionSyntax))
                {
                    Add(results, "EG0120", call.GetFirstToken());
                }

                if (Name(call) is "Select" && Lambda(call)?.Block?.Statements.Count > 1)
                {
                    Add(results, "EG0143", call.GetFirstToken());
                }

                if (Name(call) is "Where" && Lambda(call)?.Body is BinaryExpressionSyntax b &&
                    (b.IsKind(SyntaxKind.LogicalAndExpression) || b.IsKind(SyntaxKind.LogicalOrExpression)))
                {
                    Add(results, "EG0141", call.GetFirstToken());
                }

                if (Name(call) is "Where" or "Select" or "GroupBy" or "OrderBy" &&
                    call.Expression is MemberAccessExpressionSyntax { Expression: InvocationExpressionSyntax inner } &&
                    Name(inner) is "ToList" or "ToArray")
                {
                    Add(results, "EG0142", call.GetFirstToken());
                }

                if (Name(call) is "Where" && Lambda(call) is { } filter &&
                    Calls(filter).Any(c => Name(c) is "ContainsKey" or "TryGetValue" or "Find"))
                {
                    Add(results, "EG0144", call.GetFirstToken());
                }

                if (call.Expression is MemberAccessExpressionSyntax parallel &&
                    (Name(parallel.Expression) == "Task" && Name(call) == "WhenAll" || Name(parallel.Expression) == "Parallel"))
                {
                    Add(results, "EG0189", call.GetFirstToken());
                }

                if (Name(call) is "ThrowIfNull" or "ThrowIfNullOrEmpty" or "ThrowIfNullOrWhiteSpace")
                {
                    Add(results, "EG0178", call.GetFirstToken());
                }

                if (Name(call) is "Select" && Lambda(call)?.Body is AnonymousObjectCreationExpressionSyntax &&
                    call.Parent is MemberAccessExpressionSyntax)
                {
                    Add(results, "EG0336", call.GetFirstToken());
                }

                break;
            case ConditionalExpressionSyntax choice:
                if (choice.Parent is ConditionalExpressionSyntax)
                {
                    Add(results, "EG0138", choice.GetFirstToken());
                }

                if (choice.Condition is BinaryExpressionSyntax comparison &&
                    comparison.Right.IsKind(SyntaxKind.NullLiteralExpression) &&
                    (comparison.IsKind(SyntaxKind.EqualsExpression) && SyntaxFactory.AreEquivalent(comparison.Left, choice.WhenFalse) ||
                    comparison.IsKind(SyntaxKind.NotEqualsExpression) && SyntaxFactory.AreEquivalent(comparison.Left, choice.WhenTrue)))
                {
                    Add(results, "EG0183", choice.GetFirstToken());
                }

                break;
            case IfStatementSyntax branch:
                if (branch.Condition is BinaryExpressionSyntax first && first.IsKind(SyntaxKind.EqualsExpression) &&
                    branch.Else?.Statement is IfStatementSyntax { Condition: BinaryExpressionSyntax next } &&
                    next.IsKind(SyntaxKind.EqualsExpression) && SyntaxFactory.AreEquivalent(first.Left, next.Left))
                {
                    Add(results, "EG0139", branch.GetFirstToken());
                }

                if (branch.Condition is BinaryExpressionSyntax condition && condition.Left.IsKind(SyntaxKind.NullLiteralExpression))
                {
                    Add(results, "EG0140", branch.GetFirstToken());
                }

                if (branch.Condition is BinaryExpressionSyntax check && check.IsKind(SyntaxKind.IsExpression) &&
                    branch.Statement.DescendantNodes().OfType<CastExpressionSyntax>()
                    .Any(c => SyntaxFactory.AreEquivalent(c.Type, check.Right) && SyntaxFactory.AreEquivalent(c.Expression, check.Left)))
                {
                    Add(results, "EG0332", branch.GetFirstToken());
                }

                break;
            case ArgumentSyntax arg:
                if (arg.NameColon == null && IsBoolean(arg.Expression))
                {
                    Add(results, "EG0340", arg.GetFirstToken());
                }

                break;
            case PostfixUnaryExpressionSyntax postfix:
                if (postfix.IsKind(SyntaxKind.SuppressNullableWarningExpression))
                {
                    Add(results, "EG0184", postfix.OperatorToken);
                }

                break;
            case SimpleLambdaExpressionSyntax lambda:
                if (lambda.Parameter.Identifier.ValueText.Length == 1 && lambda.Ancestors().OfType<LambdaExpressionSyntax>()
                    .Any())
                {
                    Add(results, "EG0125", lambda.GetFirstToken());
                }

                break;
            case CatchClauseSyntax handler:
                if (handler.DescendantNodes().OfType<MemberAccessExpressionSyntax>()
                    .Any(a => Name(a) == "Message" && a.Ancestors().Any(n => n is CatchFilterClauseSyntax or IfStatementSyntax)))
                {
                    Add(results, "EG0175", handler.GetFirstToken());
                }

                if (Calls(handler).Any(c => Name(c) is "Show" or "WriteLine" or "ShowError" &&
                    c.ArgumentList.Arguments.Any(a => Name(a.Expression) == "Message")))
                {
                    Add(results, "EG0176", handler.GetFirstToken());
                }

                if (handler.Block.Statements.LastOrDefault() is ThrowStatementSyntax &&
                    Calls(handler).Any(c => Name(c).StartsWith("Log", StringComparison.Ordinal)))
                {
                    Add(results, "EG0177", handler.GetFirstToken());
                }

                if (handler.Filter?.DescendantNodes().OfType<MemberAccessExpressionSyntax>()
                    .Any(a => Name(a) == "InnerException") == true)
                {
                    Add(results, "EG0181", handler.GetFirstToken());
                }

                break;
            case ThrowStatementSyntax failure:
                if (failure.Expression is ObjectCreationExpressionSyntax creation &&
                    creation.ArgumentList?.Arguments.Any(a => a.Expression.IsKind(SyntaxKind.StringLiteralExpression)) == true)
                {
                    Add(results, "EG0182", failure.GetFirstToken());
                }

                break;
            case PropertyDeclarationSyntax prop:
                if (prop.AccessorList?.Accessors.Any(a => a.IsKind(SyntaxKind.SetAccessorDeclaration) &&
                    a.DescendantNodes().OfType<AssignmentExpressionSyntax>()
                        .Count() > 1) == true)
                {
                    Add(results, "EG0107", prop.GetFirstToken());
                }

                if (prop.Initializer?.Value is ArrayCreationExpressionSyntax { Initializer: not null } &&
                    ((CSharpParseOptions)prop.SyntaxTree.Options).LanguageVersion >= LanguageVersion.CSharp12)
                {
                    Add(results, "EG0132", prop.GetFirstToken());
                }

                break;
            case ForEachStatementSyntax loop:
                if (loop.Expression is IdentifierNameSyntax source &&
                    source.Identifier.ValueText.Equals(loop.Identifier.ValueText, StringComparison.OrdinalIgnoreCase))
                {
                    Add(results, "EG0130", loop.GetFirstToken());
                }

                break;
        }
    }

    private static LambdaExpressionSyntax? Lambda(InvocationExpressionSyntax call)
    {
        return call.ArgumentList.Arguments.FirstOrDefault()?.Expression as LambdaExpressionSyntax;
    }

    private static bool IsBoolean(ExpressionSyntax expression)
    {
        return expression.IsKind(SyntaxKind.TrueLiteralExpression) || expression.IsKind(SyntaxKind.FalseLiteralExpression);
    }
}
