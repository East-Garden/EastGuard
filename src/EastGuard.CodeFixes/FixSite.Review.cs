using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;

namespace EastGuard.CodeFixes;

internal sealed partial class FixSite
{
    public async Task RegisterReviewAsync(SemanticModel model)
    {
        if (_token.Parent is not { } node || node.ContainsDirectives)
        {
            return;
        }

        if (RegisterRename(model, node))
        {
            return;
        }

        var (title, changed) = Review(model, node);

        if (changed == null || await changed.GetSemanticModelAsync(Cancellation) is not { } updated)
        {
            return;
        }

        // Rebind the actual edit, including other uses in this document. Catch e.g. omitted
        // arguments, instance-qualified calls, assignments to init properties and nullable warnings.
        if (updated.GetDiagnostics(cancellationToken: Cancellation).Any(d =>
            d.Severity == DiagnosticSeverity.Error || d.Severity == DiagnosticSeverity.Warning &&
            d.Id.StartsWith("CS86", StringComparison.Ordinal)))
        {
            return;
        }

        Offer(title, changed);
    }

    private (string Title, Document? Edit) Review(SemanticModel model, SyntaxNode node)
    {
        switch (_diagnostic.Id)
        {
            case "EG0001" when node is LocalFunctionStatementSyntax local:
                return ("Move local function to a private static method", LiftFunction(local, model));
            case "EG0007":
                return ("Add the project namespace", AddNamespace());
            case "EG0106" or "EG0150" when node is PropertyDeclarationSyntax property:
                return ("Make property init-only", InitOnly(property));
            case "EG0119" when node is MethodDeclarationSyntax method:
                return ("Make private method static", Insert(method.ReturnType.SpanStart, "static "));
            case "EG0120" or "EG0341":
                return ("Extract nested call to a local", ExtractCall(node, model));
            case "EG0131" when node.FirstAncestorOrSelf<VariableDeclarationSyntax>() is { } declaration:
                return ("Use var and preserve the constructed type", UseVar(declaration, model));
            case "EG0132" when node.FirstAncestorOrSelf<PropertyDeclarationSyntax>() is { } property:
                return ("Use a collection expression", Collection(property, model));
            case "EG0138" when node.FirstAncestorOrSelf<ConditionalExpressionSyntax>() is { } nestedChoice:
                return ("Use an early return", EarlyReturn(nestedChoice, model));
            case "EG0139" when node is IfStatementSyntax branch:
                return ("Return a switch expression", SwitchExpression(branch, model));
            case "EG0140" when node is IfStatementSyntax { Condition: BinaryExpressionSyntax condition }:
                return ("Move null to the right", NullRight(condition, model));
            case "EG0141":
                return ("Split the filter into two Where calls", SplitFilter(node, model));
            case "EG0142":
                return ("Name the materialized selection", ExtractSelection(node, model));
            case "EG0146" when node is MethodDeclarationSyntax method:
                return ("Expose IReadOnlyList instead of List", ReadOnlyList(method, model));
            case "EG0154" when node is PropertyDeclarationSyntax property && !property.Modifiers.Any(SyntaxKind.StaticKeyword):
                return ("Require property initialization", Insert(property.Type.SpanStart, "required "));
            case "EG0164" or "EG0204" when node is ClassDeclarationSyntax type:
                return ("Make implementation internal", Visibility(type, "internal"));
            case "EG0178":
                return ("Use an explicit null guard", NullGuard(node, model));
            case "EG0180" when node is ClassDeclarationSyntax { Identifier.ValueText: "BusinessException" } type &&
                !type.Modifiers.Any(SyntaxKind.AbstractKeyword) && !type.Members.Any(m => m is PropertyDeclarationSyntax):
                return ("Make BusinessException abstract", Insert(type.Keyword.SpanStart, "abstract "));
            case "EG0183" when node.FirstAncestorOrSelf<ConditionalExpressionSyntax>() is { } choice:
                return ("Use the null-coalescing operator", Coalesce(choice, model));
            case "EG0184" when node is PostfixUnaryExpressionSyntax postfix &&
                model.GetTypeInfo(postfix.Operand, Cancellation).Nullability.FlowState == NullableFlowState.NotNull:
                return ("Remove redundant null suppression", Change(new TextChange(Span, "")));
            case "EG0185" when node is MethodDeclarationSyntax method:
                return ("Return an empty collection instead of null", EmptyCollection(method));
            case "EG0187" when node is MethodDeclarationSyntax method:
                return ("Use async and await", AwaitTask(method, model));
            case "EG0188" when node is MethodDeclarationSyntax method:
                return ("Require an explicit cancellation token", RequireToken(method, model));
            case "EG0190" when node is MethodDeclarationSyntax method:
                return ("Check cancellation in the loop", CheckCancellation(method, model));
            case "EG0192":
                return ("Dispose context with a using declaration", DisposeContext(node, model));
            case "EG0230" when node is PropertyDeclarationSyntax property:
                return ("Make view state an instance property", InstanceProperty(property));
            case "EG0308" when node is MethodDeclarationSyntax method:
                return ("Inherit identical interface documentation", InheritDocumentation(method, model));
            case "EG0309" when node is MethodDeclarationSyntax method:
                return ("Document explicit exceptions", DocumentThrows(method, model));
            case "EG0323" or "EG0324" or "EG0330" when node is ClassDeclarationSyntax type:
                return ("Order class members", OrderMembers(type));
            case "EG0332" when node is IfStatementSyntax branch:
                return ("Bind the checked value in a pattern", BindPattern(branch, model));
            case "EG0338" when node is TypeDeclarationSyntax nested && !nested.Members.Any(m => m is MethodDeclarationSyntax):
                return ("Make nested type private", Visibility(nested, "private"));
            case "EG0340" when node.FirstAncestorOrSelf<ArgumentSyntax>() is { } argument:
                return ("Name Boolean argument", NameArgument(argument, model));
            default:
                return ("", null);
        }
    }

    private Document Insert(int position, string value) => Change(new TextChange(new TextSpan(position, 0), value));

    private Document? UseVar(VariableDeclarationSyntax declaration, SemanticModel model)
    {
        if (declaration.Type.Span != Span || !Plain(declaration.Type) ||
            model.LookupNamespacesAndTypes(Span.Start, name: "var").Any())
        {
            return null;
        }

        if (declaration.Variables.Count != 1 || declaration.Variables[0].Initializer?.Value is not { } value)
        {
            return null;
        }

        var edit = new TextChange(Span, "var");

        if (value is ImplicitObjectCreationExpressionSyntax creation)
        {
            if (declaration.Type is NullableTypeSyntax || model.GetTypeInfo(declaration.Type, Cancellation).Type is
                INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T })
            {
                return null;
            }

            return Change(edit, new TextChange(new TextSpan(creation.NewKeyword.Span.End, 0), " " + declaration.Type));
        }

        return Change(edit);
    }

    private Document? Collection(PropertyDeclarationSyntax property, SemanticModel model)
    {
        if (property.Initializer?.Value is not ArrayCreationExpressionSyntax { Initializer: { } items } array ||
            model.GetTypeInfo(array, Cancellation) is not { Type: IArrayTypeSymbol { Rank: 1 } type } info ||
            !SymbolEqualityComparer.Default.Equals(type, info.ConvertedType))
        {
            return null;
        }

        var initializerGap = Gap(array.Type.GetLastToken(), items.OpenBraceToken);
        var typeGap = Gap(array.NewKeyword, array.Type.GetFirstToken());

        if (!White(initializerGap) || !Plain(array.Type) || !White(typeGap))
        {
            return null;
        }

        return Change(new TextChange(TextSpan.FromBounds(array.SpanStart, items.OpenBraceToken.Span.End), "["),
            new TextChange(items.CloseBraceToken.Span, "]"));
    }

    private Document? NameArgument(ArgumentSyntax argument, SemanticModel model)
    {
        if (model.GetOperation(argument, Cancellation) is not IArgumentOperation
            { Parameter: { IsParams: false, Name: { Length: > 0 } name } } ||
            argument.Parent?.Parent is not ExpressionSyntax call ||
            model.GetSymbolInfo(call, Cancellation).Symbol is not IMethodSymbol target)
        {
            return null;
        }

        var identifier = SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None ? name : "@" + name;
        var parameter = SyntaxFactory.IdentifierName(SyntaxFactory.ParseToken(identifier));
        var named = argument.WithNameColon(SyntaxFactory.NameColon(parameter));
        var replacement = call.ReplaceNode(argument, named);
        var bound = model.GetSpeculativeSymbolInfo(call.SpanStart, replacement, SpeculativeBindingOption.BindAsExpression);

        return SymbolEqualityComparer.Default.Equals(target, bound.Symbol)
            ? Insert(argument.SpanStart, identifier + ": ")
            : null;
    }

    private Document? NullRight(BinaryExpressionSyntax condition, SemanticModel model)
    {
        if (!condition.Left.IsKind(SyntaxKind.NullLiteralExpression) ||
            model.GetOperation(condition, Cancellation) is not IBinaryOperation
            { OperatorMethod: null, OperatorKind: BinaryOperatorKind.Equals or BinaryOperatorKind.NotEquals } ||
            model.GetTypeInfo(condition.Right, Cancellation).Type?.TypeKind == TypeKind.Dynamic)
        {
            return null;
        }

        return Change(new TextChange(condition.Left.Span, condition.Right.ToString()),
            new TextChange(condition.Right.Span, "null"));
    }

    private Document? Coalesce(ConditionalExpressionSyntax choice, SemanticModel model)
    {
        if (choice.Condition is not BinaryExpressionSyntax { Left: IdentifierNameSyntax name } test ||
            model.GetSymbolInfo(name, Cancellation).Symbol is not (ILocalSymbol or IParameterSymbol) ||
            model.GetOperation(test, Cancellation) is not IBinaryOperation { OperatorMethod: null } ||
            model.GetTypeInfo(name, Cancellation).Type is not { IsReferenceType: true } type ||
            !SymbolEqualityComparer.Default.Equals(type, model.GetTypeInfo(choice, Cancellation).Type) || !Plain(choice))
        {
            return null;
        }

        var fallback = test.IsKind(SyntaxKind.EqualsExpression) ? choice.WhenTrue : choice.WhenFalse;

        return Replace(choice, $"({name} ?? ({fallback}))");
    }
}
