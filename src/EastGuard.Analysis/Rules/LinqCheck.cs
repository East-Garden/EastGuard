using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace EastGuard.Analysis.Rules;

public static class LinqCheck
{
    private static readonly AssemblyName EnumerableAssembly = typeof(Enumerable).Assembly.GetName();
    private static readonly AssemblyName QueryableAssembly = typeof(Queryable).Assembly.GetName();

    /// <summary>
    /// Checks LINQ-05 for adjacent extension calls on System.Linq.Enumerable and System.Linq.Queryable.
    /// Reports the second method name when both names appear on the same physical line.
    /// </summary>
    public static IReadOnlyList<Observation> Analyze(
        CompilationUnitSyntax root,
        SemanticModel model,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var observations = new List<Observation>();
        var lines = root.SyntaxTree.GetText(cancellationToken).Lines;

        var invocations = root
            .DescendantNodes()
            .OfType<InvocationExpressionSyntax>();

        foreach (var invocation in invocations)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (invocation.ContainsDiagnostics ||
                invocation.Expression is not MemberAccessExpressionSyntax current ||
                current.Expression is not InvocationExpressionSyntax previous ||
                previous.Expression is not MemberAccessExpressionSyntax first)
            {
                continue;
            }

            var identifier = current.Name.Identifier;
            var firstLine = lines.GetLineFromPosition(first.Name.SpanStart);

            if (identifier.SpanStart >= firstLine.End)
            {
                continue;
            }

            if (IsLinq(previous, model, cancellationToken) && IsLinq(invocation, model, cancellationToken))
            {
                observations.Add(new Observation("EG0008", identifier.SpanStart, identifier.Span.Length));
            }
        }

        return observations
            .OrderBy(o => o.Start)
            .ToArray();
    }

    private static bool IsLinq(
        InvocationExpressionSyntax invocation,
        SemanticModel model,
        CancellationToken cancellationToken)
    {
        var symbol = model.GetSymbolInfo(invocation, cancellationToken).Symbol;

        if (symbol is not IMethodSymbol { ReducedFrom: { } extension })
        {
            return false;
        }

        var type = extension.ContainingType;
        var assembly = type.Name switch
        {
            nameof(Enumerable) => EnumerableAssembly,
            nameof(Queryable) => QueryableAssembly,
            _ => null
        };

        // Local types can share a full name. Allow other framework versions from the same publisher.
        var identity = type.ContainingAssembly.Identity;

        if (assembly == null || identity.Name != assembly.Name ||
            !identity.PublicKeyToken.SequenceEqual(assembly.GetPublicKeyToken() ?? []))
        {
            return false;
        }

        var frameworkType = model.Compilation.GetTypeByMetadataName("System.Linq." + type.Name);

        return SymbolEqualityComparer.Default.Equals(type, frameworkType);
    }
}
