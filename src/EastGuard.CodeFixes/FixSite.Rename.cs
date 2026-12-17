using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Rename;

namespace EastGuard.CodeFixes;

internal sealed partial class FixSite
{
    private bool RegisterRename(SemanticModel model, SyntaxNode node)
    {
        ISymbol? symbol;
        string? name;

        switch (_diagnostic.Id)
        {
            case "EG0115" or "EG0116" when node is MethodDeclarationSyntax method:
                symbol = model.GetDeclaredSymbol(method, Cancellation);
                var current = method.Identifier.ValueText;
                name = _diagnostic.Id == "EG0115" ? "Find" + current.Substring(3) : current + "ById";
                break;
            case "EG0124" or "EG0128" when node is VariableDeclaratorSyntax variable:
                symbol = model.GetDeclaredSymbol(variable, Cancellation);
                var original = variable.Identifier.ValueText;
                var bare = original.TrimStart('_');
                if (bare.Length == 0 || _diagnostic.Id == "EG0128" && char.ToLowerInvariant(bare[0]) is not (>= 'a' and <= 'z'))
                {
                    return true;
                }

                name = _diagnostic.Id == "EG0128" ? "_" + LowerFirst(bare) : Expand(bare);

                if (_diagnostic.Id == "EG0124" && original.StartsWith("_", StringComparison.Ordinal))
                {
                    name = "_" + name;
                }

                break;
            case "EG0125" when node.FirstAncestorOrSelf<SimpleLambdaExpressionSyntax>() is { } lambda:
                symbol = model.GetDeclaredSymbol(lambda.Parameter, Cancellation);
                name = Role((symbol as IParameterSymbol)?.Type);
                break;
            case "EG0129" when node is PropertyDeclarationSyntax property:
                symbol = model.GetDeclaredSymbol(property, Cancellation);
                var text = property.Identifier.ValueText;
                var suffix = text.EndsWith("ID", StringComparison.Ordinal) ? 2 : 3;
                name = text.Substring(0, text.Length - suffix + 1) + text.Substring(text.Length - suffix + 1).ToLowerInvariant();
                break;
            case "EG0130" when node is ForEachStatementSyntax loop:
                symbol = model.GetDeclaredSymbol(loop, Cancellation);
                name = "current" + UpperFirst(loop.Identifier.ValueText);
                break;
            case "EG0265" when node is MethodDeclarationSyntax test:
                var subject = test.DescendantNodes().OfType<VariableDeclaratorSyntax>()
                    .First(v => v.Identifier.ValueText == "sut");
                symbol = model.GetDeclaredSymbol(subject, Cancellation);
                var subjectType = (symbol as ILocalSymbol)?.Type;
                name = subjectType?.Name.EndsWith("Service", StringComparison.Ordinal) == true
                    ? "service"
                    : Role(subjectType);
                break;
            case "EG0329":
                RenameFile();
                return true;
            default:
                return false;
        }

        if (symbol == null || string.IsNullOrEmpty(name) || name == symbol.Name || !SyntaxFacts.IsValidIdentifier(name!) ||
            symbol.IsOverride || symbol.IsAbstract || symbol.IsVirtual ||
            symbol is ILocalSymbol or IParameterSymbol &&
                node.FirstAncestorOrSelf<BaseMethodDeclarationSyntax>()?.DescendantTokens()
                    .Any(t => t.ValueText == name) == true ||
            model.LookupSymbols(symbol.Locations[0].SourceSpan.Start, name: name).Any() ||
            symbol.ContainingType?.GetMembers(name!).Length > 0 ||
            symbol.ContainingType?.AllInterfaces.SelectMany(i => i.GetMembers(symbol.Name))
                .Any(m => SymbolEqualityComparer.Default.Equals(symbol.ContainingType.FindImplementationForInterfaceMember(m), symbol)) == true)
        {
            return true;
        }

        var solution = Document.Project.Solution;
        var action = CodeAction.Create($"Rename '{symbol.Name}' to '{name}'",
            token => Renamer.RenameSymbolAsync(solution, symbol, new SymbolRenameOptions(), name!, token),
            _diagnostic.Id);
        _context.RegisterCodeFix(action, _diagnostic);

        return true;
    }

    private void RenameFile()
    {
        var name = _token.ValueText + ".cs";
        var project = Document.Project;

        if (project.Documents.Any(d => string.Equals(d.Name, name, StringComparison.OrdinalIgnoreCase) &&
            d.Folders.SequenceEqual(Document.Folders)) || Document.GetLinkedDocumentIds().Length != 0 ||
            !project.Solution.Workspace.CanApplyChange(ApplyChangesKind.ChangeDocumentInfo))
        {
            return;
        }

        var renamed = project.Solution.WithDocumentName(Document.Id, name);

        if (Document.FilePath is { } path)
        {
            var target = Path.Combine(Path.GetDirectoryName(path) ?? "", name);

            if (project.Solution.GetDocumentIdsWithFilePath(target).Any())
            {
                return;
            }

            renamed = renamed.WithDocumentFilePath(Document.Id, target);
        }

        var action = CodeAction.Create($"Rename file to '{name}'", _ => Task.FromResult(renamed), _diagnostic.Id);
        _context.RegisterCodeFix(action, _diagnostic);
    }

    private static string Expand(string name) => name switch
    {
        "ct" => "cancellationToken",
        "db" => "database",
        "ctx" => "context",
        "repo" => "repository",
        "ex" => "exception",
        _ => name
    };

    private static string Role(ITypeSymbol? type)
    {
        return type is { TypeKind: TypeKind.Class or TypeKind.Struct, SpecialType: SpecialType.None, IsAnonymousType: false }
            ? LowerFirst(type.Name)
            : "item";
    }

    private static string LowerFirst(string name) =>
        name.Length == 0 ? "" : char.ToLowerInvariant(name[0]) + name.Substring(1);

    private static string UpperFirst(string name) => char.ToUpperInvariant(name[0]) + name.Substring(1);
}
