using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace EastGuard.Analysis.Rules;

public static class SemanticChecks
{
    public static IEnumerable<Observation> ReviewUnboundCalls(CompilationUnitSyntax root, CancellationToken token)
    {
        var check = new NestedCallCheck(null, null, token);

        foreach (var argument in root.DescendantNodes().OfType<ArgumentSyntax>())
        {
            token.ThrowIfCancellationRequested();

            if (check.Analyze(argument) is { } finding)
            {
                yield return finding;
            }
        }
    }

    public static IEnumerable<Observation> Analyze(
        CompilationUnitSyntax root,
        SemanticModel model,
        CancellationToken token)
    {
        return Analyze(root, model, token, null);
    }

    public static IEnumerable<Observation> Analyze(
        CompilationUnitSyntax root,
        SemanticModel model,
        CancellationToken token,
        ProjectAssemblies? projects)
    {
        projects ??= new ProjectAssemblies(model.Compilation, null);
        var nestedCalls = new NestedCallCheck(model, projects, token);

        foreach (var node in root.DescendantNodes())
        {
            token.ThrowIfCancellationRequested();

            if (node is ArgumentSyntax argument && nestedCalls.Analyze(argument) is { } finding)
            {
                yield return finding;
            }

            if (node.ContainsDiagnostics)
            {
                continue;
            }

            if (node is VariableDeclarationSyntax declaration && CanInfer(declaration, model, token))
            {
                yield return new Observation("EG0131", declaration.Type.SpanStart, declaration.Type.Span.Length);
            }

            if (node is not MethodDeclarationSyntax method || method.Body == null && method.ExpressionBody == null ||
                model.GetDeclaredSymbol(method, token) is not IMethodSymbol symbol)
            {
                continue;
            }

            if (ForwardsTask(method, symbol, model, token))
            {
                yield return new Observation("EG0187", method.Identifier.SpanStart, method.Identifier.Span.Length);
            }

            if (!symbol.IsStatic && symbol.DeclaredAccessibility == Accessibility.Private &&
                symbol.MethodKind == MethodKind.Ordinary && !symbol.IsPartialDefinition &&
                symbol.PartialDefinitionPart == null && symbol.GetAttributes().IsEmpty &&
                model.GetOperation(method, token) is IMethodBodyOperation body &&
                !body.Descendants().Any(o => o is IInvalidOperation or
                    IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ContainingTypeInstance }))
            {
                yield return new Observation("EG0119", method.Identifier.SpanStart, method.Identifier.Span.Length);
            }
        }
    }

    private static bool CanInfer(VariableDeclarationSyntax declaration, SemanticModel model, CancellationToken token)
    {
        if (declaration.Parent is not (LocalDeclarationStatementSyntax or ForStatementSyntax or UsingStatementSyntax) ||
            declaration.Parent is LocalDeclarationStatementSyntax { IsConst: true } ||
            declaration.Type.IsVar || declaration.Type is RefTypeSyntax ||
            declaration.Variables.Count != 1 ||
            declaration.Variables[0] is not { Initializer.Value: { } value } ||
            value is CollectionExpressionSyntax or AnonymousFunctionExpressionSyntax or StackAllocArrayCreationExpressionSyntax ||
            value.IsKind(SyntaxKind.DefaultLiteralExpression))
        {
            return false;
        }

        var declared = model.GetTypeInfo(declaration.Type, token).Type;
        var inferred = model.GetTypeInfo(value, token).Type;

        return declared is { TypeKind: not (TypeKind.Error or TypeKind.Dynamic), IsTupleType: false } &&
            (value is ImplicitObjectCreationExpressionSyntax ||
             inferred?.TypeKind != TypeKind.Dynamic && SymbolEqualityComparer.IncludeNullability.Equals(declared, inferred));
    }

    private static bool ForwardsTask(MethodDeclarationSyntax method, IMethodSymbol symbol, SemanticModel model, CancellationToken token)
    {
        if (symbol.IsAsync || symbol.ReturnType is not INamedTypeSymbol result ||
            result.Name is not ("Task" or "ValueTask") || result.ContainingNamespace.ToDisplayString() != "System.Threading.Tasks")
        {
            return false;
        }

        var statements = method.Body?.Statements;
        var expression = method.ExpressionBody?.Expression ??
            (statements is { Count: 1 } && statements.Value[0] is ReturnStatementSyntax statement
                ? statement.Expression
                : null);

        return expression is InvocationExpressionSyntax invocation &&
            model.GetSymbolInfo(invocation, token).Symbol is IMethodSymbol called &&
            SymbolEqualityComparer.Default.Equals(called.ReturnType, result);
    }
}
