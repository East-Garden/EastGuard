using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace EastGuard.Analysis.Rules;

public static class DocumentChecks
{
    public static IEnumerable<Observation> Analyze(
        CompilationUnitSyntax root,
        SourceText text,
        FileStyle style,
        string? projectPath,
        string? rootNamespace,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = root.SyntaxTree.FilePath;
        var name = Path.GetFileNameWithoutExtension(path);
        var types = root.DescendantNodes()
            .OfType<BaseTypeDeclarationSyntax>()
            .Where(t => t.Parent is BaseNamespaceDeclarationSyntax or CompilationUnitSyntax)
            .Take(2)
            .ToArray();

        if (types.Length == 1 && name is not ("Program" or "GlobalUsings" or "") &&
            name != null && name.IndexOf('.') < 0 && name != types[0].Identifier.ValueText)
        {
            var type = types[0];
            yield return new Observation("EG0329", type.Identifier.SpanStart, type.Identifier.Span.Length);
        }

        var expected = GetExpectedNamespace(path, projectPath, rootNamespace);

        if (expected != null)
        {
            foreach (var ns in root.Members.OfType<BaseNamespaceDeclarationSyntax>())
            {
                if (ns.Name.ToString() != expected)
                {
                    yield return new Observation("EG0331", ns.Name.SpanStart, ns.Name.Span.Length);
                }
            }
        }

        var tabs = style.IndentStyle == "tab";
        var size = int.TryParse(style.IndentSize, out var value) && value > 0 ? value : 4;

        foreach (var statement in root.DescendantNodes().OfType<StatementSyntax>())
        {
            cancellationToken.ThrowIfCancellationRequested();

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

    private static string? GetExpectedNamespace(string path, string? projectPath, string? rootNamespace)
    {
        if (string.IsNullOrEmpty(rootNamespace) || string.IsNullOrEmpty(projectPath) ||
            !Path.IsPathRooted(path) || !Path.IsPathRooted(projectPath))
        {
            return null;
        }

        var projectDirectory = Path.GetDirectoryName(projectPath)!
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var comparison = Path.DirectorySeparatorChar == '\\'
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
        var normalizedPath = path.Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar);

        if (!normalizedPath.StartsWith(projectDirectory, comparison))
        {
            return null;
        }

        var folder = Path.GetDirectoryName(normalizedPath.Substring(projectDirectory.Length));

        return folder == null || folder.Length == 0
            ? rootNamespace
            : rootNamespace + "." + folder.Replace(Path.DirectorySeparatorChar, '.');
    }
}
