using System.Collections.Immutable;
using EastGuard.Analysis.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace EastGuard.Analysis;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class EastGuardAnalyzer : DiagnosticAnalyzer
{
    // Keep the host independent of the CLI and its JSON reader. Catalog tests check these entries.
    private static readonly ImmutableArray<DiagnosticDescriptor> Ruleset =
        ImmutableArray.Create(
            Create("EG0001", "CS-06", "Local function"),
            Create("EG0002", "CS-08", "Implementation in an interface"),
            Create("EG0003", "DOK-07", "Region directive"),
            Create("EG0004", "FL-02", "Branch or loop without braces"),
            Create("EG0005", "STR-03", "Block-scoped namespace"),
            Create("EG0006", "FMT-03", "Line exceeds 120 characters"),
            Create("EG0007", "STR-03", "Type in the global namespace"),
            Create("EG0008", "LINQ-05", "Multiple LINQ calls on one line"),
            Create("EG0009", "FMT-07", "Trailing comma in an initializer"),
            Create("EG0010", "FMT-09", "Missing blank line before return"));

    private static readonly ImmutableDictionary<string, DiagnosticDescriptor> ById =
        Ruleset.ToImmutableDictionary(rule => rule.Id);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => Ruleset;

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSemanticModelAction(AnalyzeDocument);
    }

    private static DiagnosticDescriptor Create(string id, string rule, string message)
    {
        return new DiagnosticDescriptor(
            id, message, $"{rule} · {message}{{0}}", "EastGuard", DiagnosticSeverity.Warning, isEnabledByDefault: true);
    }

    private static void AnalyzeDocument(SemanticModelAnalysisContext context)
    {
        var token = context.CancellationToken;
        var model = context.SemanticModel;
        var tree = model.SyntaxTree;
        var root = tree.GetCompilationUnitRoot(token);
        var style = FileStyle.FromProject(context.Options.AnalyzerConfigOptionsProvider.GetOptions(tree));

        if (style.IsGenerated(tree.FilePath, root) || MigrationContext.HasDesigner(root, model, token))
        {
            return;
        }

        var syntax = SyntaxChecks.Analyze(root, tree.GetText(token), token);
        var semantic = LinqCheck.Analyze(root, model, token);
        var language = ((CSharpParseOptions)tree.Options).LanguageVersion;

        foreach (var observation in syntax.Concat(semantic))
        {
            token.ThrowIfCancellationRequested();

            if (language < LanguageVersion.CSharp10 && observation.Id is "EG0005" or "EG0007")
            {
                continue;
            }

            var span = new TextSpan(observation.Start, observation.Length);
            var conflict = style.FindConflict(observation.Id);
            var detail = conflict == null ? "" : ". " + conflict;
            context.ReportDiagnostic(Diagnostic.Create(ById[observation.Id], Location.Create(tree, span), detail));
        }
    }
}
