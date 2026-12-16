using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace EastGuard.Analysis.Rules;

public static class MigrationContext
{
    /// <summary>
    /// Detects a migration paired with its designer through the same partial type. Both files
    /// remain part of the compilation while the caller skips style checks on the migration.
    /// </summary>
    public static bool HasDesigner(
        CompilationUnitSyntax root,
        SemanticModel model,
        CancellationToken cancellationToken)
    {
        if (root.Members.Count != 1 || root.Members[0] is not BaseNamespaceDeclarationSyntax scope ||
            scope.Members.Count != 1 || scope.Members[0] is not ClassDeclarationSyntax declaration ||
            !declaration.Modifiers.Any(SyntaxKind.PartialKeyword))
        {
            return false;
        }

        var type = model.GetDeclaredSymbol(declaration, cancellationToken);
        var parent = type?.BaseType;

        if (type == null || parent == null ||
            parent.ContainingAssembly?.Name != "Microsoft.EntityFrameworkCore.Relational")
        {
            return false;
        }

        var migration = model.Compilation.GetTypeByMetadataName("Microsoft.EntityFrameworkCore.Migrations.Migration");

        if (!SymbolEqualityComparer.Default.Equals(parent, migration))
        {
            return false;
        }

        var designer = Path.ChangeExtension(root.SyntaxTree.FilePath, ".Designer.cs");
        var comparison = Path.DirectorySeparatorChar == '\\'
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        return type.DeclaringSyntaxReferences.Any(r =>
            r.SyntaxTree != root.SyntaxTree && string.Equals(r.SyntaxTree.FilePath, designer, comparison));
    }
}
