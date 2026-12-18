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
    private static readonly ImmutableArray<DiagnosticDescriptor> Ruleset =
        AnalyzerDescriptors.ById.Values.OrderBy(rule => rule.Id, StringComparer.Ordinal).ToImmutableArray();

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => Ruleset;

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            var naming = NamingEnabled(start.Options, start.CancellationToken);
            var properties = start.Options.AnalyzerConfigOptionsProvider.GlobalOptions;
            properties.TryGetValue("build_property.EastGuardProjectOutputs", out var outputs);
            var projects = new ProjectAssemblies(start.Compilation, outputs);
            start.RegisterSemanticModelAction(document => AnalyzeDocument(document, naming, projects));
        });
        context.RegisterAdditionalFileAction(AnalyzeComponent);
        context.RegisterCompilationAction(AnalyzeProject);
    }

    private static bool NamingEnabled(AnalyzerOptions options, CancellationToken token)
    {
        var properties = options.AnalyzerConfigOptionsProvider.GlobalOptions;

        if (properties.TryGetValue($"build_property.{NamingSettings.EnvironmentKey}", out var value) &&
            !string.IsNullOrEmpty(value))
        {
            return NamingSettings.ParseSwitch(value) == true;
        }

        var files = options.AdditionalFiles
            .Where(file => file.Path.EndsWith(NamingSettings.FileName, StringComparison.OrdinalIgnoreCase))
            .Take(2)
            .ToArray();

        return files.Length == 1 && files[0].GetText(token) is { } config &&
            NamingSettings.ReadConfig(config.ToString()) == true;
    }

    private static void AnalyzeDocument(SemanticModelAnalysisContext context, bool naming, ProjectAssemblies projects)
    {
        var token = context.CancellationToken;
        var model = context.SemanticModel;
        var tree = model.SyntaxTree;
        var root = tree.GetCompilationUnitRoot(token);
        var options = context.Options.AnalyzerConfigOptionsProvider;
        var style = FileStyle.FromProject(options.GetOptions(tree));

        if (style.IsGenerated(tree.FilePath, root) || MigrationContext.HasDesigner(root, model, token))
        {
            return;
        }

        var text = tree.GetText(token);
        options.GlobalOptions.TryGetValue("build_property.MSBuildProjectFullPath", out var projectPath);
        options.GlobalOptions.TryGetValue("build_property.RootNamespace", out var rootNamespace);
        var syntax = SyntaxChecks.Analyze(root, text, token);
        var reviews = ReviewChecks.Analyze(root, token);
        var document = DocumentChecks.Analyze(root, text, style, projectPath, rootNamespace, token);
        var linq = LinqCheck.Analyze(root, model, token);
        var semantic = SemanticChecks.Analyze(root, model, token, projects);
        var observations = syntax
            .Concat(reviews)
            .Concat(document)
            .Concat(linq)
            .Concat(semantic);
        var language = ((CSharpParseOptions)tree.Options).LanguageVersion;

        foreach (var observation in observations)
        {
            token.ThrowIfCancellationRequested();

            if (language < LanguageVersion.CSharp10 && observation.Id is "EG0005" or "EG0007")
            {
                continue;
            }

            var span = new TextSpan(observation.Start, observation.Length);
            var conflict = style.FindConflict(observation.Id);
            var detail = conflict == null ? "" : ". " + conflict;
            var diagnostic = Create(observation.Id, Location.Create(tree, span), detail);
            context.ReportDiagnostic(diagnostic);
        }

        if (naming)
        {
            foreach (var review in NamingChecks.Analyze(root, model, token))
            {
                var evidence = review.Evidence.Select(span => Location.Create(tree, span));
                var diagnostic = Diagnostic.Create(AnalyzerDescriptors.ById[review.Id],
                    Location.Create(tree, review.Identifier), evidence, properties: null, review.Message);
                context.ReportDiagnostic(diagnostic);
            }
        }
    }

    private static void AnalyzeComponent(AdditionalFileAnalysisContext context)
    {
        var path = context.AdditionalFile.Path;

        if (!ComponentChecks.IsComponent(path) || context.AdditionalFile.GetText(context.CancellationToken) is not { } text)
        {
            return;
        }

        var paired = context.Compilation.SyntaxTrees.Any(tree => tree.FilePath == path + ".cs");
        var result = ComponentChecks.Analyze(path, text, paired, context.CancellationToken);

        foreach (var observation in result.Observations)
        {
            var span = new TextSpan(observation.Start, observation.Length);
            var location = Location.Create(path, span, text.Lines.GetLinePositionSpan(span));
            var diagnostic = Create(observation.Id, location);
            context.ReportDiagnostic(diagnostic);
        }
    }

    private static void AnalyzeProject(CompilationAnalysisContext context)
    {
        var options = context.Options.AnalyzerConfigOptionsProvider.GlobalOptions;

        if (!options.TryGetValue("build_property.MSBuildProjectFullPath", out var path) || string.IsNullOrEmpty(path))
        {
            return;
        }

        var location = Location.Create(path, default, default);

        foreach (var id in ProjectChecks.Analyze(path, context.Compilation.Options))
        {
            var diagnostic = Create(id, location);
            context.ReportDiagnostic(diagnostic);
        }

        options.TryGetValue("build_property.TargetFramework", out var framework);
        var files = context.Options.AdditionalFiles
            .Where(file => file.Path.EndsWith(ArchitectureGraphFile.Suffix, StringComparison.OrdinalIgnoreCase))
            .Take(2)
            .ToArray();

        if (files.Length == 1 && files[0].GetText(context.CancellationToken) is { } text &&
            ArchitectureGraphFile.Read(text, context.CancellationToken) is { } graph)
        {
            ReportArchitecture(context, graph, path, framework, location);
        }
    }

    private static void ReportArchitecture(
        CompilationAnalysisContext context, ArchitectureGraph graph, string path, string? framework, Location location)
    {
        var comparison = Path.DirectorySeparatorChar == '\\'
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        for (var index = 0; index < graph.Projects.Count; index++)
        {
            var project = graph.Projects[index];

            if (!project.Path.Equals(path, comparison) || (project.Framework ?? "") != (framework ?? ""))
            {
                continue;
            }

            foreach (var route in graph.FindApplicationRoutes(index, context.CancellationToken))
            {
                var diagnostic = Create("EG0011", location, route);
                context.ReportDiagnostic(diagnostic);
            }
        }
    }

    private static Diagnostic Create(string id, Location location, string detail = "")
    {
        return Diagnostic.Create(AnalyzerDescriptors.ById[id], location, detail);
    }
}
