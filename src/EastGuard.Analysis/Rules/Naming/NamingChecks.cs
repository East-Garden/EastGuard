using System.Collections.Immutable;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;

namespace EastGuard.Analysis.Rules;

public sealed record NamingReview(string Id, TextSpan Identifier, string Message, ImmutableArray<TextSpan> Evidence);

public static partial class NamingChecks
{
    private const int MaxOperations = 24;
    private const int MaxNameLength = 160;
    private static readonly Regex Words = new(
        @"\p{Lu}+(?!\p{Ll})|\p{Lu}?\p{Ll}+|\p{Lo}+|\d+", RegexOptions.CultureInvariant);

    /// <summary>Ask at most one question per method, supported by operations in the current compilation.</summary>
    public static IEnumerable<NamingReview> Analyze(
        CompilationUnitSyntax root,
        SemanticModel model,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        foreach (var declaration in root.DescendantNodes().OfType<MethodDeclarationSyntax>())
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (declaration.ContainsDiagnostics || declaration.Body == null && declaration.ExpressionBody == null ||
                declaration.Identifier.ValueText.Length > MaxNameLength)
            {
                continue;
            }

            // Avoid binding bodies whose names cannot match any of the three reviews.
            var words = Split(declaration.Identifier.ValueText);

            if (!CanMatch(words) || model.GetDeclaredSymbol(declaration, cancellationToken) is not { } method ||
                !Eligible(method, cancellationToken) ||
                model.GetOperation(declaration, cancellationToken) is not IMethodBodyOperation body)
            {
                continue;
            }

            var graph = ControlFlowGraph.Create(body, cancellationToken);
            var scope = new BoundMethod(method, model, cancellationToken);

            if (!scope.Collect(graph))
            {
                continue;
            }

            var identifier = declaration.Identifier.Span;

            if (Write(scope, words, graph) is { } write)
            {
                yield return scope.Review(identifier, "EG0902", write, "Should this query change state?");
            }
            else if (Contradiction(scope, words) is { } result)
            {
                yield return scope.Review(identifier, "EG0901", result, "Does the result match the name?");
            }
            else if (Vague(scope, words) is { } vague)
            {
                yield return scope.Review(identifier, "EG0903", vague, "Does the name convey this operation?");
            }
        }
    }

    private static bool CanMatch(string[] words)
    {
        return IsQuery(words) || IsGeneric(words) || words.Any(w => Opposite(w) != null) ||
            words.FirstOrDefault() is "current" or "process" or "take" or "trim" or "remove" or "skip" or
                "increment" or "decrement" or "sin" or "sine" or "cos" or "cosine";
    }

    private static bool Eligible(IMethodSymbol method, CancellationToken token)
    {
        if (method.MethodKind != MethodKind.Ordinary || method.Parameters.Length > 12 ||
            method.PartialDefinitionPart != null || method.ContainingType.TypeKind == TypeKind.Interface ||
            method.IsOverride || !method.ExplicitInterfaceImplementations.IsEmpty ||
            method.GetAttributes().Any(a => a.AttributeClass?.Name is
                "FactAttribute" or "TheoryAttribute" or "TestAttribute" or "TestMethodAttribute" or
                "OnDeserializedAttribute" or "OnSerializingAttribute" or "OnSerializedAttribute" or
                "OnDeserializingAttribute" or "ModuleInitializerAttribute" or "UnmanagedCallersOnlyAttribute"))
        {
            return false;
        }

        foreach (var contract in method.ContainingType.AllInterfaces)
        {
            token.ThrowIfCancellationRequested();

            foreach (var member in contract.GetMembers(method.Name))
            {
                if (Same(method, method.ContainingType.FindImplementationForInterfaceMember(member)))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static string[] Split(string name)
    {
        return Words.Matches(name).Cast<Match>()
            .Select(m => m.Value.ToLowerInvariant())
            .Where(w => w != "async")
            .ToArray();
    }

    private static bool Incidental(string target)
    {
        return Split(target).Any(w => w is "cache" or "cached" or "logger" or "logging" or "log" or "trace" or
            "debug" or "console" or "telemetry" or "metrics");
    }

    private static bool Same(ISymbol? left, ISymbol? right) =>
        left != null && SymbolEqualityComparer.Default.Equals(left, right);

    private static IOperation Unwrap(IOperation op)
    {
        while (op is IConversionOperation { IsImplicit: true, OperatorMethod: null } conversion)
        {
            op = conversion.Operand;
        }

        return op;
    }

    private static bool IsParameter(IOperation op)
    {
        var value = Unwrap(op);

        return value is IParameterReferenceOperation { Parameter.RefKind: RefKind.None } &&
            (Same(value.Type, op.Type) || value.Type?.IsReferenceType == true && op.Type?.IsReferenceType == true);
    }

    private static (IParameterSymbol Parameter, IOperation Result)? Selector(BoundMethod scope, IOperation op)
    {
        if (op is not IDelegateCreationOperation { Target: IFlowAnonymousFunctionOperation lambda } ||
            scope.Original(lambda) is not IAnonymousFunctionOperation function ||
            function.Symbol.Parameters.Length != 1 || function.Body.Operations.Length != 1 ||
            function.Body.Operations[0] is not IReturnOperation { ReturnedValue: { } result })
        {
            return null;
        }

        return (function.Symbol.Parameters[0], result);
    }

    private static string Target(IInvocationOperation call)
    {
        var method = call.TargetMethod.ReducedFrom ?? call.TargetMethod;

        return method.ContainingType.SpecialType == SpecialType.System_String
            ? $"string.{method.Name}"
            : Target(method.OriginalDefinition);
    }

    private static string Target(ISymbol symbol)
    {
        var name = $"{symbol.ContainingType}.{symbol.Name}";

        if (!name.StartsWith("System.", StringComparison.Ordinal))
        {
            return name;
        }

        // A user type under System cannot establish a framework operation.
        var identity = symbol.ContainingAssembly.Identity;
        var key = BitConverter.ToString(identity.PublicKeyToken.ToArray());
        var trusted = identity.Name switch
        {
            "System.Private.CoreLib" => key == "7C-EC-85-D7-BE-A7-79-8E",
            "System.Core" or "mscorlib" => key == "B7-7A-5C-56-19-34-E0-89",
            "System.Runtime" or "System.Linq" or "System.Linq.Queryable" => key == "B0-3F-5F-7F-11-D5-0A-3A",
            "netstandard" => key == "CC-7B-13-FF-CD-2D-DD-51",
            _ => false
        };

        return trusted ? name : $"other::{name}";
    }

    private sealed record Evidence(string Description, params IOperation[] Sites);
}
