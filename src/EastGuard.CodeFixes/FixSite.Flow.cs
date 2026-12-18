using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;

namespace EastGuard.CodeFixes;

internal sealed partial class FixSite
{
    private Document? ExtractCall(SyntaxNode node, SemanticModel model)
    {
        // Keep evaluation order. Only hoist the first argument of a direct method call.
        if (node.FirstAncestorOrSelf<InvocationExpressionSyntax>() is not { Parent: ArgumentSyntax argument } ||
            argument.Parent?.Parent is not InvocationExpressionSyntax { Expression: IdentifierNameSyntax } call ||
            call.Parent is not StatementSyntax { Parent: BlockSyntax } statement ||
            statement is not (ReturnStatementSyntax or ExpressionStatementSyntax) ||
            call.ArgumentList.Arguments.Count(a => a.Expression is InvocationExpressionSyntax) != 1 ||
            call.ArgumentList.Arguments.FirstOrDefault()?.Expression is not InvocationExpressionSyntax value ||
            model.GetSymbolInfo(call, Cancellation).Symbol is not IMethodSymbol { MethodKind: MethodKind.Ordinary } ||
            model.GetSymbolInfo(value, Cancellation).Symbol is not IMethodSymbol { ReturnsByRef: false, ReturnsByRefReadonly: false } inner ||
            inner.ReturnType.TypeKind == TypeKind.Dynamic || statement.ContainsDirectives ||
            model.GetOperation(call, Cancellation) is not IInvocationOperation operation ||
            operation.TargetMethod is { IsPartialDefinition: true, PartialImplementationPart: null } ||
            operation.TargetMethod.GetAttributes().Any(a =>
                a.AttributeClass?.ToDisplayString() == "System.Diagnostics.ConditionalAttribute") ||
            operation.TargetMethod.Parameters.Any(p => p.GetAttributes().Any(a =>
                a.AttributeClass?.Name == "CallerArgumentExpressionAttribute")))
        {
            return null;
        }

        var name = LowerFirst(inner.Name) + "Result";

        if (model.LookupSymbols(Span.Start, name: name).Any() || statement.Parent!.DescendantTokens().Any(t => t.ValueText == name))
        {
            return null;
        }

        var declaration = $"var {name} = {value};" + _newline + Indent(statement.SpanStart);

        return Change(new TextChange(new TextSpan(statement.SpanStart, 0), declaration), new TextChange(value.Span, name));
    }

    private Document? SwitchExpression(IfStatementSyntax branch, SemanticModel model)
    {
        if (branch.Condition is not BinaryExpressionSyntax { Left: IdentifierNameSyntax key } ||
            model.GetSymbolInfo(key, Cancellation).Symbol is not (ILocalSymbol or IParameterSymbol) ||
            !Plain(branch))
        {
            return null;
        }

        var indent = Indent(branch.SpanStart);
        var arms = new List<string>();
        StatementSyntax? current = branch;

        while (current is IfStatementSyntax part)
        {
            if (part.Condition is not BinaryExpressionSyntax test ||
                model.GetOperation(test, Cancellation) is not IBinaryOperation
                { OperatorKind: BinaryOperatorKind.Equals, OperatorMethod: null } comparison ||
                !SyntaxFactory.AreEquivalent(test.Left, key) ||
                !MatchesConstantPattern(comparison, model.GetConstantValue(test.Right, Cancellation)) ||
                ReturnedWithoutConversion(part.Statement, model) is not { } value)
            {
                return null;
            }

            arms.Add($"{test.Right} => {value},");
            current = part.Else?.Statement;
        }

        if (ReturnedWithoutConversion(current, model) is not { } fallback)
        {
            return null;
        }

        arms.Add($"_ => {fallback}");
        var line = _newline + indent;
        var body = string.Join(line + _unit, arms);

        return Replace(branch, $"return {key} switch{line}{{{line}{_unit}{body}{line}}};");
    }

    private static bool MatchesConstantPattern(IBinaryOperation comparison, Optional<object?> constant)
    {
        // A constant pattern matches NaN and compares string values even for an object input.
        // The original equality operator can instead return false or compare object identity.
        if (!constant.HasValue || constant.Value is double.NaN or float.NaN)
        {
            return false;
        }

        return constant.Value == null || comparison.LeftOperand.Type is
            { IsValueType: true } or { SpecialType: SpecialType.System_String };
    }

    private ExpressionSyntax? ReturnedWithoutConversion(StatementSyntax? statement, SemanticModel model)
    {
        if (statement is BlockSyntax { Statements.Count: 1 } block)
        {
            statement = block.Statements[0];
        }

        // A switch can infer a common type before converting to the return type,
        // e.g. turning a boxed int into a boxed double.
        return statement is ReturnStatementSyntax { Expression: { } value } &&
            model.GetConversion(value, Cancellation).IsIdentity ? value : null;
    }

    private Document? NullGuard(SyntaxNode node, SemanticModel model)
    {
        if (node.FirstAncestorOrSelf<InvocationExpressionSyntax>() is not { Parent: ExpressionStatementSyntax statement } call ||
            call.ArgumentList.Arguments.Count != 1 || call.ArgumentList.Arguments[0].Expression is not IdentifierNameSyntax name ||
            model.GetSymbolInfo(call, Cancellation).Symbol is not IMethodSymbol { Name: "ThrowIfNull" } helper ||
            !SymbolEqualityComparer.Default.Equals(helper.ContainingType,
                model.Compilation.GetTypeByMetadataName("System.ArgumentNullException")) ||
            model.GetTypeInfo(name, Cancellation).Type?.IsReferenceType != true ||
            statement.Parent is not BlockSyntax || !Plain(statement))
        {
            return null;
        }

        var line = _newline + Indent(statement.SpanStart);

        return Replace(statement, $"if ({name} is null){line}{{{line}{_unit}" +
            $"throw new global::System.ArgumentNullException(nameof({name}));{line}}}");
    }

    private Document? AwaitTask(MethodDeclarationSyntax method, SemanticModel model)
    {
        if (model.GetDeclaredSymbol(method, Cancellation)?.ReturnType is not INamedTypeSymbol result ||
            method.ParameterList.Parameters.Any(p => p.Modifiers.Any(t => t.IsKind(SyntaxKind.RefKeyword) ||
                t.IsKind(SyntaxKind.OutKeyword) || t.IsKind(SyntaxKind.InKeyword))))
        {
            return null;
        }

        var modifier = new TextChange(new TextSpan(method.ReturnType.SpanStart, 0), "async ");
        var statement = method.Body?.Statements.FirstOrDefault() as ReturnStatementSyntax;
        var expression = method.ExpressionBody?.Expression ?? statement?.Expression;

        if (expression == null)
        {
            return null;
        }

        if (!result.IsGenericType && statement != null)
        {
            return Change(modifier, new TextChange(statement.ReturnKeyword.Span, "await"));
        }

        return Change(modifier, new TextChange(new TextSpan(expression.SpanStart, 0), "await "));
    }

    private static bool IsToken(ParameterSyntax parameter, SemanticModel model)
    {
        return model.GetDeclaredSymbol(parameter)?.Type.ToDisplayString() == "System.Threading.CancellationToken";
    }

    private Document? RequireToken(MethodDeclarationSyntax method, SemanticModel model)
    {
        var edits = new List<TextChange>();

        foreach (var parameter in method.ParameterList.Parameters)
        {
            if (parameter.Default != null && IsToken(parameter, model) && Plain(parameter))
            {
                edits.Add(new TextChange(TextSpan.FromBounds(parameter.Identifier.Span.End, parameter.Span.End), ""));
            }
        }

        return edits.Count == 0 ? null : Change(edits.ToArray());
    }

    private Document? CheckCancellation(MethodDeclarationSyntax method, SemanticModel model)
    {
        var token = method.ParameterList.Parameters.FirstOrDefault(p => IsToken(p, model));

        if (token == null || method.Body == null ||
            method.DescendantNodes().OfType<IdentifierNameSyntax>()
                .Any(n => n.Identifier.ValueText == token.Identifier.ValueText))
        {
            return null;
        }

        var edits = new List<TextChange>();

        foreach (var statement in method.Body.Statements)
        {
            var body = statement switch
            {
                ForStatementSyntax loop => loop.Statement,
                CommonForEachStatementSyntax loop => loop.Statement,
                WhileStatementSyntax loop => loop.Statement,
                _ => null
            };

            if (body is BlockSyntax block)
            {
                var indent = Indent(block.SpanStart);
                var check = _newline + indent + _unit + token.Identifier.Text + ".ThrowIfCancellationRequested();";

                if (Line(block.SpanStart).LineNumber == Line(block.OpenBraceToken.GetNextToken().SpanStart).LineNumber)
                {
                    check += _newline + indent + (block.Statements.Count == 0 ? "" : _unit);
                }

                edits.Add(new TextChange(new TextSpan(block.OpenBraceToken.Span.End, 0), check));
            }
        }

        return edits.Count == 0 ? null : Change(edits.ToArray());
    }

    private Document? DisposeContext(SyntaxNode node, SemanticModel model)
    {
        var call = node.FirstAncestorOrSelf<InvocationExpressionSyntax>();
        var expression = call?.Parent as AwaitExpressionSyntax ?? (ExpressionSyntax?)call;

        if (call == null || call.SpanStart != Span.Start ||
            model.GetSymbolInfo(call, Cancellation).Symbol is not IMethodSymbol factory ||
            factory.Name == "CreateDbContextAsync" && expression is not AwaitExpressionSyntax ||
            expression?.Parent is not EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax variable } ||
            variable.Parent?.Parent is not LocalDeclarationStatementSyntax { Declaration.Variables.Count: 1 } local ||
            local.Parent is not BlockSyntax block || model.GetTypeInfo(expression, Cancellation).Type is not { } type ||
            !type.AllInterfaces.Any(i => i.SpecialType == SpecialType.System_IDisposable) ||
            model.GetDeclaredSymbol(variable, Cancellation) is not ILocalSymbol context ||
            model.AnalyzeDataFlow(block) is not { Succeeded: true } flow ||
            flow.Captured.Contains(context, SymbolEqualityComparer.Default))
        {
            return null;
        }

        // Reject the first possible transfer of ownership, including aliases, arguments
        // and field assignments. Only allow direct calls that finish within this scope.
        foreach (var use in block.DescendantNodes().OfType<IdentifierNameSyntax>())
        {
            Cancellation.ThrowIfCancellationRequested();

            if (use.Identifier.ValueText == context.Name &&
                SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(use, Cancellation).Symbol, context) &&
                !IsLocalContextCall(use, model))
            {
                return null;
            }
        }

        return Insert(local.SpanStart, "using ");
    }

    private bool IsLocalContextCall(IdentifierNameSyntax use, SemanticModel model)
    {
        if (use.Parent is not MemberAccessExpressionSyntax { Parent: InvocationExpressionSyntax call } access ||
            access.Expression != use || model.GetSymbolInfo(call, Cancellation).Symbol is not IMethodSymbol method ||
            method.IsStatic || method.IsExtensionMethod || method.Name is "Dispose" or "DisposeAsync")
        {
            return false;
        }

        // SaveChanges returns the number of entries written. A discarded Task can outlive the block.
        return call.Parent is AwaitExpressionSyntax { Parent: ExpressionStatementSyntax } ||
            call.Parent is ExpressionStatementSyntax && (method.ReturnsVoid && !method.IsAsync ||
                method.ReturnType.SpecialType == SpecialType.System_Int32);
    }
}
