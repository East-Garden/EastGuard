using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace EastGuard.Analysis.Rules;

internal sealed class NestedCallCheck(SemanticModel? model, ProjectAssemblies? projects, CancellationToken token)
{
    public Observation? Analyze(ArgumentSyntax argument)
    {
        if (argument.Parent is not ArgumentListSyntax { Parent: { } outer } ||
            outer is not (InvocationExpressionSyntax or BaseObjectCreationExpressionSyntax or
                ConstructorInitializerSyntax or PrimaryConstructorBaseTypeSyntax))
        {
            return null;
        }

        var call = Unwrap(argument.Expression, out var awaited);

        if (call == null)
        {
            return null;
        }

        if (call.Expression is IdentifierNameSyntax { Identifier.Text: "nameof" } &&
            (model == null || model.GetOperation(call, token) is INameOfOperation))
        {
            return null;
        }

        var id = Classify(call, outer, awaited);

        if (id == null)
        {
            return null;
        }

        var name = call.Expression switch
        {
            MemberAccessExpressionSyntax access => access.Name.Identifier,
            MemberBindingExpressionSyntax binding => binding.Name.Identifier,
            _ => call.Expression.GetFirstToken()
        };

        return new Observation(id, name.SpanStart, name.Span.Length);
    }

    private string? Classify(InvocationExpressionSyntax call, SyntaxNode outer, bool awaited)
    {
        if (model == null || projects == null || outer.ContainsDiagnostics ||
            model.GetSymbolInfo(call, token).Symbol is not IMethodSymbol selected ||
            model.GetSymbolInfo(outer, token).Symbol is not IMethodSymbol target ||
            selected.ReturnType.TypeKind == TypeKind.Error)
        {
            return "EG0120";
        }

        var method = (selected.ReducedFrom ?? selected).OriginalDefinition;

        if (NestedCallContracts.IsMatcher(method, call, outer, model, token))
        {
            return null;
        }

        if (projects.Contains(method) || awaited || IsAsync(selected))
        {
            return "EG0341";
        }

        foreach (var argument in call.ArgumentList.Arguments)
        {
            token.ThrowIfCancellationRequested();

            if (Unwrap(argument.Expression, out _) is { } child &&
                (child.Expression is not IdentifierNameSyntax { Identifier.Text: "nameof" } ||
                    model.GetOperation(child, token) is not INameOfOperation))
            {
                return "EG0341";
            }
        }

        if (NestedCallContracts.IsSimpleValue(method, target.OriginalDefinition) && IsSimple(call, model))
        {
            return null;
        }

        return "EG0120";
    }

    private static InvocationExpressionSyntax? Unwrap(ExpressionSyntax expression, out bool awaited)
    {
        awaited = false;

        while (true)
        {
            switch (expression)
            {
                case AwaitExpressionSyntax wait:
                    awaited = true;
                    expression = wait.Expression;
                    break;
                case ParenthesizedExpressionSyntax parentheses:
                    expression = parentheses.Expression;
                    break;
                case PostfixUnaryExpressionSyntax suppression when
                    suppression.IsKind(SyntaxKind.SuppressNullableWarningExpression):
                    expression = suppression.Operand;
                    break;
                case CastExpressionSyntax cast:
                    expression = cast.Expression;
                    break;
                case ConditionalAccessExpressionSyntax conditional:
                    expression = conditional.WhenNotNull;
                    break;
                default:
                    return expression as InvocationExpressionSyntax;
            }
        }
    }

    private static bool IsAsync(IMethodSymbol method)
    {
        if (method.IsAsync)
        {
            return true;
        }

        var type = method.ReturnType;

        return type.Name is "Task" or "ValueTask" &&
            type.ContainingNamespace?.ToDisplayString() == "System.Threading.Tasks" &&
            NestedCallContracts.IsRuntime(type.ContainingAssembly.Identity);
    }

    private bool IsSimple(InvocationExpressionSyntax call, SemanticModel model)
    {
        if (model.GetOperation(call, token) is not IInvocationOperation operation)
        {
            return false;
        }

        if (operation.Parent is IConditionalAccessOperation ||
            operation.Parent is IConversionOperation { OperatorMethod: not null })
        {
            return false;
        }

        foreach (var part in operation.Descendants())
        {
            token.ThrowIfCancellationRequested();

            switch (part)
            {
                case IArgumentOperation { Parameter.RefKind: RefKind.None, InConversion.IsUserDefined: false }:
                case IConversionOperation { OperatorMethod: null, Conversion.IsUserDefined: false }:
                case IInstanceReferenceOperation or ILocalReferenceOperation or IParameterReferenceOperation:
                case ILiteralOperation or IDefaultValueOperation or IFieldReferenceOperation:
                case IUnaryOperation { OperatorMethod: null, OperatorKind: UnaryOperatorKind.Minus }:
                case IPropertyReferenceOperation property when IsSimpleProperty(property.Property):
                    continue;
                default:
                    return false;
            }
        }

        return true;
    }

    private bool IsSimpleProperty(IPropertySymbol property)
    {
        if (property is { Name: "Today", ContainingType.SpecialType: SpecialType.System_DateTime })
        {
            return true;
        }

        // A referenced project's getter body is unavailable to command-line compiler analyzers.
        if (!SymbolEqualityComparer.Default.Equals(property.ContainingAssembly, model?.Compilation.Assembly) ||
            property.IsVirtual || property.IsAbstract || property.IsOverride ||
            property.DeclaringSyntaxReferences.Length != 1)
        {
            return false;
        }

        var declaration = property.DeclaringSyntaxReferences[0].GetSyntax(token);

        return declaration is PropertyDeclarationSyntax { AccessorList: { } list } &&
            list.Accessors.All(a => a.Body == null && a.ExpressionBody == null);
    }
}
