using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace EastGuard.Analysis.Rules;

public static class ProjectChecks
{
    public static IEnumerable<string> Analyze(string projectPath, CompilationOptions options)
    {
        if (Path.GetFileNameWithoutExtension(projectPath).Split('.').Length < 3)
        {
            yield return "EG0202";
        }

        if (options is CSharpCompilationOptions csharp &&
            (csharp.NullableContextOptions != NullableContextOptions.Enable || !NullableWarningIsError(csharp)))
        {
            yield return "EG0186";
        }
    }

    private static bool NullableWarningIsError(CSharpCompilationOptions options)
    {
        return options.GeneralDiagnosticOption == ReportDiagnostic.Error ||
            options.SpecificDiagnosticOptions.TryGetValue("CS8602", out var severity) &&
            severity == ReportDiagnostic.Error;
    }
}
