using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;

namespace EastGuard.CodeFixes;

internal sealed partial class FixSite
{
    private Document? EarlyReturn(ConditionalExpressionSyntax nested, SemanticModel model)
    {
        if (nested.Parent is not ConditionalExpressionSyntax
            { Parent: ReturnStatementSyntax { Parent: BlockSyntax } statement } outer ||
            outer.Condition == nested || !Plain(statement) ||
            model.GetTypeInfo(outer.Condition, Cancellation).Type?.SpecialType != SpecialType.System_Boolean ||
            !SymbolEqualityComparer.Default.Equals(model.GetTypeInfo(outer, Cancellation).Type,
                model.GetTypeInfo(outer, Cancellation).ConvertedType))
        {
            return null;
        }

        var line = _newline + Indent(statement.SpanStart);
        var condition = outer.WhenFalse == nested ? outer.Condition.ToString() : $"!({outer.Condition})";
        var first = outer.WhenFalse == nested ? outer.WhenTrue : outer.WhenFalse;

        return Replace(statement, $"if ({condition}){line}{{{line}{_unit}return {first};{line}}}{line}{line}return {nested};");
    }

    private Document? BindPattern(IfStatementSyntax branch, SemanticModel model)
    {
        if (branch.Condition is not BinaryExpressionSyntax { Left: IdentifierNameSyntax source } test ||
            model.GetTypeInfo(test.Right, Cancellation).Type is not { IsReferenceType: true } ||
            !IsStableSource(source, branch, model))
        {
            return null;
        }

        var name = "matched" + UpperFirst(source.Identifier.ValueText);

        if (model.LookupSymbols(test.SpanStart, name: name).Any() || branch.ContainsDirectives)
        {
            return null;
        }

        var edits = branch.Statement.DescendantNodes(n => n is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax))
            .OfType<CastExpressionSyntax>()
            .Where(c => SyntaxFactory.AreEquivalent(c.Expression, source) &&
                SyntaxFactory.AreEquivalent(c.Type, test.Right) && Plain(c))
            .Select(c => new TextChange(c.Span, name))
            .ToList();

        if (edits.Count == 0)
        {
            return null;
        }

        edits.Add(new TextChange(new TextSpan(test.Span.End, 0), " " + name));

        return Change(edits.ToArray());
    }

    private bool IsStableSource(IdentifierNameSyntax source, IfStatementSyntax branch, SemanticModel model)
    {
        var symbol = model.GetSymbolInfo(source, Cancellation).Symbol;

        if (symbol is not (ILocalSymbol { RefKind: RefKind.None } or IParameterSymbol { RefKind: RefKind.None }) ||
            model.AnalyzeDataFlow(branch.Statement) is not { Succeeded: true } flow ||
            flow.WrittenInside.Contains(symbol, SymbolEqualityComparer.Default) ||
            flow.Captured.Contains(symbol, SymbolEqualityComparer.Default))
        {
            return false;
        }

        // A write through an alias established before the test need not appear in WrittenInside.
        var scope = branch.FirstAncestorOrSelf<MemberDeclarationSyntax>();
        var body = scope is null or GlobalStatementSyntax ? (SyntaxNode)_root : scope;

        foreach (var node in body.DescendantNodes())
        {
            Cancellation.ThrowIfCancellationRequested();

            if (node is RefExpressionSyntax or MakeRefExpressionSyntax or ArgumentSyntax { RefKindKeyword.RawKind: not 0 } &&
                node.DescendantNodes().OfType<IdentifierNameSyntax>()
                    .Any(n => n.Identifier.ValueText == symbol.Name &&
                        SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(n, Cancellation).Symbol, symbol)))
            {
                return false;
            }
        }

        return true;
    }

    private InvocationExpressionSyntax? EnumerableCall(SyntaxNode node, SemanticModel model, params string[] names)
    {
        return node.AncestorsAndSelf().OfType<InvocationExpressionSyntax>()
            .FirstOrDefault(c => c.SpanStart == node.SpanStart &&
                model.GetSymbolInfo(c, Cancellation).Symbol is IMethodSymbol { ReducedFrom: { } method } &&
                names.Contains(method.Name) && method.ContainingType.ToDisplayString() == "System.Linq.Enumerable");
    }

    private Document? SplitFilter(SyntaxNode node, SemanticModel model)
    {
        var call = EnumerableCall(node, model, "Where");

        if (call?.ArgumentList.Arguments.FirstOrDefault()?.Expression is not SimpleLambdaExpressionSyntax
            { ExpressionBody: BinaryExpressionSyntax test } lambda ||
            !test.IsKind(SyntaxKind.LogicalAndExpression) || !Plain(call) ||
            test.Left.IsKind(SyntaxKind.LogicalAndExpression) || test.Right.IsKind(SyntaxKind.LogicalAndExpression) ||
            model.GetOperation(test, Cancellation) is not IBinaryOperation { OperatorMethod: null } ||
            model.AnalyzeDataFlow(test) is not { Succeeded: true, WrittenInside.Length: 0 })
        {
            return null;
        }

        var indent = Indent(call.SpanStart) + _unit;

        return Replace(call, $"{call.Expression}({lambda.Parameter} => {test.Left})" +
            $"{_newline}{indent}.Where({lambda.Parameter} => {test.Right})");
    }

    private Document? ExtractSelection(SyntaxNode node, SemanticModel model)
    {
        var materialize = EnumerableCall(node, model, "ToList", "ToArray");

        if (materialize?.Parent is not MemberAccessExpressionSyntax { Parent: InvocationExpressionSyntax query } ||
            query.Parent is not ReturnStatementSyntax { Parent: BlockSyntax block } statement ||
            statement.ContainsDirectives || block.DescendantTokens().Any(t => t.ValueText == "selection") ||
            model.LookupSymbols(statement.SpanStart, name: "selection").Any())
        {
            return null;
        }

        var line = _newline + Indent(statement.SpanStart);
        var declaration = $"var selection = {materialize};{line}{line}";

        return Change(new TextChange(new TextSpan(statement.SpanStart, 0), declaration),
            new TextChange(materialize.Span, "selection"));
    }

    private Document? ReadOnlyList(MethodDeclarationSyntax method, SemanticModel model)
    {
        var list = method.ReturnType.DescendantNodesAndSelf().OfType<GenericNameSyntax>()
            .FirstOrDefault(n => n.Identifier.ValueText == "List");

        if (list == null || model.GetTypeInfo(list, Cancellation).Type is not INamedTypeSymbol type ||
            !SymbolEqualityComparer.Default.Equals(type.OriginalDefinition,
                model.Compilation.GetTypeByMetadataName("System.Collections.Generic.List`1")) ||
            method.DescendantNodes().Any(n => n is ImplicitObjectCreationExpressionSyntax))
        {
            return null;
        }

        return Change(new TextChange(list.Identifier.Span, "IReadOnlyList"));
    }

    private Document? EmptyCollection(MethodDeclarationSyntax method)
    {
        if (method.ReturnType is not NullableTypeSyntax nullable ||
            method.ExpressionBody?.Expression is not LiteralExpressionSyntax literal ||
            !literal.IsKind(SyntaxKind.NullLiteralExpression))
        {
            return null;
        }

        return Change(new TextChange(nullable.QuestionToken.Span, ""), new TextChange(literal.Span, "[]"));
    }

    private Document? InheritDocumentation(MethodDeclarationSyntax method, SemanticModel model)
    {
        var docs = method.GetLeadingTrivia().Where(t => t.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia))
            .ToArray();

        if (docs.Length != 1 || model.GetDeclaredSymbol(method, Cancellation) is not { } symbol)
        {
            return null;
        }

        var type = symbol.ContainingType;
        var contracts = type.AllInterfaces.SelectMany(i => i.GetMembers(symbol.Name))
            .Where(m => SymbolEqualityComparer.Default.Equals(type.FindImplementationForInterfaceMember(m), symbol))
            .ToArray();

        if (contracts.Length != 1 || contracts[0].DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(Cancellation)
            is not MethodDeclarationSyntax declaration ||
            !declaration.GetLeadingTrivia().Any(t => t.ToFullString() == docs[0].ToFullString()))
        {
            return null;
        }

        return Change(new TextChange(docs[0].FullSpan, "/// <inheritdoc />" + _newline));
    }
}
