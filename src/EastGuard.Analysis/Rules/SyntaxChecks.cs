using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace EastGuard.Analysis.Rules;

public static class SyntaxChecks
{
    private const int RecommendedLineLength = 120;

    /// <summary>
    /// Checks the syntax tree and text of the same document version. The caller selects handwritten
    /// documents, applies project rules, and reports compilation errors.
    /// </summary>
    public static IReadOnlyList<Observation> Analyze(
        CompilationUnitSyntax root,
        SourceText text,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var observations = new List<Observation>();
        var hasGlobalType = false;

        foreach (var node in root.DescendantNodes())
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (node.ContainsDiagnostics && node.GetDiagnostics().Any(d => d.Severity == DiagnosticSeverity.Error))
            {
                continue;
            }

            switch (node)
            {
                case LocalFunctionStatementSyntax function:
                    var localFunction = At("EG0001", function.Identifier);
                    observations.Add(localFunction);
                    break;
                case MemberDeclarationSyntax { Parent: InterfaceDeclarationSyntax } member:
                    if (FindImplementation(member) is SyntaxToken token)
                    {
                        var implementation = At("EG0002", token);
                        observations.Add(implementation);
                    }

                    break;
                case NamespaceDeclarationSyntax declaration:
                    var blockNamespace = At("EG0005", declaration.NamespaceKeyword);
                    observations.Add(blockNamespace);
                    break;
                case InitializerExpressionSyntax or CollectionExpressionSyntax
                    or AnonymousObjectCreationExpressionSyntax:
                    if (FormattingCheck.FindTrailingComma(node) is SyntaxToken comma)
                    {
                        var trailingComma = At("EG0009", comma);
                        observations.Add(trailingComma);
                    }

                    break;
                case BlockSyntax block:
                    FormattingCheck.CheckReturns(block, text, observations);
                    break;
                case BaseTypeDeclarationSyntax { Parent: CompilationUnitSyntax } type when !hasGlobalType:
                    var globalType = At("EG0007", type.Identifier);
                    observations.Add(globalType);
                    hasGlobalType = true;
                    break;
                case DelegateDeclarationSyntax { Parent: CompilationUnitSyntax } declaration when !hasGlobalType:
                    var globalDelegate = At("EG0007", declaration.Identifier);
                    observations.Add(globalDelegate);
                    hasGlobalType = true;
                    break;
                case StatementSyntax or ElseClauseSyntax:
                    if (FindMissingBraces(node) is SyntaxToken keyword)
                    {
                        var missingBraces = At("EG0004", keyword);
                        observations.Add(missingBraces);
                    }

                    break;
            }
        }

        if (root.ContainsDirectives)
        {
            AddRegions(root, observations, cancellationToken);
        }

        AddLongLines(text, observations, cancellationToken);

        return observations
            .OrderBy(o => o.Start)
            .ToArray();
    }

    private static Observation At(string id, SyntaxToken token)
    {
        return new Observation(id, token.SpanStart, token.Span.Length);
    }

    private static SyntaxToken? FindImplementation(MemberDeclarationSyntax member)
    {
        // Report a property or event once even if multiple accessors contain code.
        if (member is BaseMethodDeclarationSyntax method && (method.Body != null || method.ExpressionBody != null))
        {
            return method switch
            {
                MethodDeclarationSyntax declaration => declaration.Identifier,
                ConstructorDeclarationSyntax constructor => constructor.Identifier,
                OperatorDeclarationSyntax operation => operation.OperatorToken,
                ConversionOperatorDeclarationSyntax conversion => conversion.OperatorKeyword,
                _ => null
            };
        }

        if (member is not BasePropertyDeclarationSyntax property)
        {
            return null;
        }

        var hasAccessorBody = property.AccessorList?.Accessors
            .Any(a => a.Body != null || a.ExpressionBody != null) == true;

        return property switch
        {
            PropertyDeclarationSyntax p when hasAccessorBody || p.ExpressionBody != null => p.Identifier,
            IndexerDeclarationSyntax i when hasAccessorBody || i.ExpressionBody != null => i.ThisKeyword,
            EventDeclarationSyntax e when hasAccessorBody => e.Identifier,
            _ => null
        };
    }

    private static SyntaxToken? FindMissingBraces(SyntaxNode node)
    {
        return node switch
        {
            IfStatementSyntax { Statement: not BlockSyntax } branch => branch.IfKeyword,
            ElseClauseSyntax { Statement: not (BlockSyntax or IfStatementSyntax) } alternative =>
                alternative.ElseKeyword,
            ForStatementSyntax { Statement: not BlockSyntax } loop => loop.ForKeyword,
            CommonForEachStatementSyntax { Statement: not BlockSyntax } loop => loop.ForEachKeyword,
            WhileStatementSyntax { Statement: not BlockSyntax } loop => loop.WhileKeyword,
            DoStatementSyntax { Statement: not BlockSyntax } loop => loop.DoKeyword,
            _ => null
        };
    }

    private static void AddRegions(
        CompilationUnitSyntax root,
        List<Observation> observations,
        CancellationToken cancellationToken)
    {
        foreach (var trivia in root.DescendantTrivia())
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (trivia.IsKind(SyntaxKind.RegionDirectiveTrivia) &&
                trivia.GetStructure() is RegionDirectiveTriviaSyntax { IsActive: true } region)
            {
                var start = region.HashToken.SpanStart;
                observations.Add(new Observation("EG0003", start, region.RegionKeyword.Span.End - start));
            }
        }
    }

    private static void AddLongLines(
        SourceText text,
        List<Observation> observations,
        CancellationToken cancellationToken)
    {
        foreach (var line in text.Lines)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var excess = line.Span.Length - RecommendedLineLength;

            if (excess > 0)
            {
                observations.Add(new Observation("EG0006", line.Start + RecommendedLineLength, excess));
            }
        }
    }
}
