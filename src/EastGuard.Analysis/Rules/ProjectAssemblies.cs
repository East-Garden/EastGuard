using Microsoft.CodeAnalysis;

namespace EastGuard.Analysis.Rules;

public sealed class ProjectAssemblies
{
    private readonly HashSet<ISymbol> _projects = new(SymbolEqualityComparer.Default);

    public ProjectAssemblies(Compilation compilation, string? outputs)
    {
        _projects.Add(compilation.Assembly);
        var files = (outputs ?? "").Split('|');
        var paths = new HashSet<string>(files, StringComparer.Ordinal);

        foreach (var reference in compilation.References)
        {
            if (reference is CompilationReference ||
                reference is PortableExecutableReference { FilePath: { } path } && paths.Contains(path))
            {
                if (compilation.GetAssemblyOrModuleSymbol(reference) is IAssemblySymbol assembly)
                {
                    _projects.Add(assembly);
                }
            }
        }
    }

    internal bool Contains(IMethodSymbol method)
    {
        return _projects.Contains(method.ContainingAssembly);
    }
}
