using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace EastGuard.Analysis.Rules;

public static class LinqCheck
{
    private static readonly byte[] FrameworkToken = [0xb7, 0x7a, 0x5c, 0x56, 0x19, 0x34, 0xe0, 0x89];
    private static readonly byte[] LinqToken = [0xb0, 0x3f, 0x5f, 0x7f, 0x11, 0xd5, 0x0a, 0x3a];
    private static readonly byte[] NetStandardToken = [0xcc, 0x7b, 0x13, 0xff, 0xcd, 0x2d, 0xdd, 0x51];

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

        if (type.Name is not (nameof(Enumerable) or nameof(Queryable)))
        {
            return false;
        }

        var identity = type.ContainingAssembly.Identity;
        var trusted = identity.Name switch
        {
            "System.Core" => identity.PublicKeyToken.SequenceEqual(FrameworkToken),
            "System.Linq" when type.Name == nameof(Enumerable) => identity.PublicKeyToken.SequenceEqual(LinqToken),
            "System.Linq.Queryable" when type.Name == nameof(Queryable) => identity.PublicKeyToken.SequenceEqual(LinqToken),
            "netstandard" => identity.PublicKeyToken.SequenceEqual(NetStandardToken),
            _ => false
        };

        if (!trusted)
        {
            return false;
        }

        var frameworkType = model.Compilation.GetTypeByMetadataName("System.Linq." + type.Name);

        return SymbolEqualityComparer.Default.Equals(type, frameworkType);
    }
}
