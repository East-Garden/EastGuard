using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace EastGuard.Cli.Scanning;

internal static class CompilationCheck
{
    public static async Task<ImmutableArray<Diagnostic>> GetDiagnosticsAsync(
        Project project,
        Compilation compilation,
        CancellationToken cancellationToken)
    {
        var diagnostics = compilation.GetDiagnostics(cancellationToken);

        // A project may deliberately suppress specific warnings promoted to errors by its build.
        if (!diagnostics.Any(d => d.IsWarningAsError))
        {
            return diagnostics;
        }

        var suppressors = project.AnalyzerReferences
            .SelectMany(reference => reference.GetAnalyzers(project.Language))
            .OfType<DiagnosticSuppressor>()
            .ToImmutableArray<DiagnosticAnalyzer>();

        if (suppressors.IsEmpty)
        {
            return diagnostics;
        }

        var driver = compilation.WithAnalyzers(suppressors, project.AnalyzerOptions);

        return await driver.GetAllDiagnosticsAsync(cancellationToken);
    }
}
