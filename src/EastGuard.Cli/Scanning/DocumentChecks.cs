using EastGuard.Analysis.Rules;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace EastGuard.Cli.Scanning;

internal static class DocumentChecks
{
    public static IEnumerable<Observation> Analyze(SourceInput input, SourceText text)
    {
        var path = input.Root.SyntaxTree.FilePath;
        var name = Path.GetFileNameWithoutExtension(path);
        var types = input.Root.DescendantNodes()
            .OfType<BaseTypeDeclarationSyntax>()
            .Where(t => t.Parent is BaseNamespaceDeclarationSyntax or CompilationUnitSyntax)
            .Take(2)
            .ToArray();

        if (types is [var type] && name is not ("Program" or "GlobalUsings" or "") &&
            !name.Contains('.') && name != type.Identifier.ValueText)
        {
            yield return new Observation("EG0329", type.Identifier.SpanStart, type.Identifier.Span.Length);
        }

        if (input.RootNamespace != null && input.Project != null && Path.IsPathFullyQualified(path))
        {
            var directory = Path.GetDirectoryName(input.Project.Path)!;
            var folder = Path.GetRelativePath(directory, Path.GetDirectoryName(path)!);
            var expected = folder == "." ? input.RootNamespace : input.RootNamespace + "." + folder.Replace(Path.DirectorySeparatorChar, '.');

            if (!folder.StartsWith("..", StringComparison.Ordinal))
            {
                foreach (var ns in input.Root.Members.OfType<BaseNamespaceDeclarationSyntax>())
                {
                    if (ns.Name.ToString() != expected)
                    {
                        yield return new Observation("EG0331", ns.Name.SpanStart, ns.Name.Span.Length);
                    }
                }
            }
        }

        var tabs = input.Style.IndentStyle == "tab";
        var size = int.TryParse(input.Style.IndentSize, out var value) && value > 0 ? value : 4;

        foreach (var statement in input.Root.DescendantNodes().OfType<StatementSyntax>())
        {
            if (statement.Parent is not BlockSyntax block || statement.ContainsDiagnostics)
            {
                continue;
            }

            var line = text.Lines.GetLineFromPosition(statement.SpanStart);
            var parent = text.Lines.GetLineFromPosition(block.OpenBraceToken.SpanStart);
            var prefix = text.ToString(TextSpan.FromBounds(line.Start, statement.SpanStart));
            var indent = text.ToString(TextSpan.FromBounds(parent.Start, block.OpenBraceToken.SpanStart));

            if (string.IsNullOrWhiteSpace(prefix) && string.IsNullOrWhiteSpace(indent) &&
                (tabs ? prefix != indent + "\t" : prefix.Length - indent.Length != size || prefix.Contains('\t')))
            {
                yield return new Observation("EG0314", statement.SpanStart, statement.GetFirstToken().Span.Length);
            }
        }
    }
}
