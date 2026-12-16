using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;

namespace EastGuard.Naming.Roslyn;

internal static class MethodExtractor
{
    /// <summary>Collect fresh bound facts for an eligible document and its current project variant.</summary>
    public static Extraction Extract(
        SemanticModel model,
        string project,
        string framework,
        string file,
        string split,
        CancellationToken token,
        Change changes = Change.None)
    {
        token.ThrowIfCancellationRequested();
        var tree = model.SyntaxTree;
        var text = tree.GetText(token);
        var declarations = tree.GetRoot(token).DescendantNodes().OfType<MethodDeclarationSyntax>();
        var methods = ImmutableArray.CreateBuilder<LocalMethod>();
        var skips = ImmutableDictionary.CreateBuilder<string, int>();

        foreach (var declaration in declarations)
        {
            token.ThrowIfCancellationRequested();
            var symbol = model.GetDeclaredSymbol(declaration, token);
            var reason = Exclusion(declaration, symbol);

            if (reason != null)
            {
                skips[reason] = skips.GetValueOrDefault(reason) + 1;

                continue;
            }

            var facts = new MethodFacts(symbol!, text);

            var graph = model.GetOperation(declaration, token) is IMethodBodyOperation body
                ? ControlFlowGraph.Create(body, token)
                : null;

            if (graph == null || !facts.Collect(graph, token))
            {
                skips["unsupported"] = skips.GetValueOrDefault("unsupported") + 1;

                continue;
            }

            var identifier = Locate(text, declaration.Identifier.Span);
            var signature = symbol!.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat);
            var identity = string.Join('\0', project, framework, file, signature, identifier.Start.ToString());
            var id = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)));
            var method = new LocalMethod(project, framework, file, signature, identifier,
                facts.Evidence, facts.CreateInput(id, split));
            methods.Add(changes == Change.None || method.Input.Truncated
                ? method
                : BoundPatterns.Extract(method, symbol.ContainingType.Name, model, graph, text, changes, token));
        }

        return new Extraction(methods.ToImmutable(), skips.ToImmutable());
    }

    internal static Position Locate(SourceText text, TextSpan span)
    {
        var line = text.Lines.GetLinePosition(span.Start);

        return new Position(span.Start, span.Length, line.Line + 1, line.Character + 1);
    }

    private static string? Exclusion(MethodDeclarationSyntax declaration, IMethodSymbol? symbol)
    {
        if (declaration.Body == null && declaration.ExpressionBody == null)
        {
            return "noBody";
        }

        if (symbol == null || declaration.ContainsDiagnostics || symbol.PartialDefinitionPart != null ||
            symbol.ContainingType.TypeKind == TypeKind.Interface)
        {
            return "unsupported";
        }

        if (symbol.IsOverride || !symbol.ExplicitInterfaceImplementations.IsEmpty || ImplementsInterface(symbol))
        {
            return "contract";
        }

        if (symbol.MethodKind != MethodKind.Ordinary)
        {
            return "unsupported";
        }

        if (symbol.GetAttributes().Any(a => a.AttributeClass?.Name is
            "FactAttribute" or "TheoryAttribute" or "TestAttribute" or "TestMethodAttribute" or
            "OnDeserializedAttribute" or "OnSerializingAttribute" or "OnSerializedAttribute" or
            "OnDeserializingAttribute" or "ModuleInitializerAttribute" or "UnmanagedCallersOnlyAttribute"))
        {
            return "callback";
        }

        return null;
    }

    private static bool ImplementsInterface(IMethodSymbol method)
    {
        var type = method.ContainingType;

        foreach (var contract in type.AllInterfaces)
        {
            foreach (var member in contract.GetMembers(method.Name))
            {
                if (SymbolEqualityComparer.Default.Equals(method, type.FindImplementationForInterfaceMember(member)))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
