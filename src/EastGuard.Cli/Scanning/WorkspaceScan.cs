using System.Diagnostics;
using EastGuard.Analysis.Rules;
using EastGuard.Cli.Runs;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.MSBuild;
using Microsoft.VisualStudio.SolutionPersistence.Serializer;

namespace EastGuard.Cli.Scanning;

internal static class WorkspaceScan
{
    public static async Task AnalyzeAsync(
        AnalysisRun run,
        SourceScan scan,
        IProgress<string>? progress,
        ProjectRoleProfile? profile,
        CancellationToken cancellationToken)
    {
        var clock = Stopwatch.StartNew();
        using var workspace = MSBuildWorkspace.Create();
        workspace.SkipUnrecognizedProjects = false;
        workspace.LoadMetadataForReferencedProjects = false;
        var isProject = run.Target.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase);
        var expected = new List<string>();

        if (isProject)
        {
            expected.Add(run.Target);
            await workspace.OpenProjectAsync(run.Target, cancellationToken: cancellationToken);
        }
        else
        {
            var serializer = SolutionSerializers.GetSerializerByMoniker(run.Target)
                ?? throw new InvalidDataException("Unknown solution format.");
            var model = await serializer.OpenAsync(run.Target, cancellationToken);
            var folder = new FileInfo(run.Target).DirectoryName ?? Environment.CurrentDirectory;

            foreach (var entry in model.SolutionProjects)
            {
                var path = entry.FilePath.Replace('\\', Path.DirectorySeparatorChar);
                expected.Add(Path.GetFullPath(path, folder));
            }

            await workspace.OpenSolutionAsync(run.Target, cancellationToken: cancellationToken);
        }

        var projects = workspace.CurrentSolution.Projects
            .OrderBy(p => p.FilePath, StringComparer.Ordinal)
            .ThenBy(p => p.Name, StringComparer.Ordinal)
            .ToArray();

        var comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        foreach (var path in expected)
        {
            if (!projects.Any(p => string.Equals(p.FilePath, path, comparison)))
            {
                run.Issues.Add($"Project missing from the workspace – {path}");
            }
        }

        run.Timings.LoadMs = clock.ElapsedMilliseconds;

        if (profile is { Generate: true } && projects.Length > 0 &&
            run.Issues.Count == 0 && workspace.Diagnostics.Count == 0)
        {
            await profile.CreateAsync(workspace.CurrentSolution, run, cancellationToken);
        }

        for (var index = 0; index < projects.Length; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var project = projects[index];
            var projectProgress = progress == null ? null : new ProjectProgress(progress, index + 1, projects.Length);
            projectProgress?.Preparing();
            var directory = Path.GetDirectoryName(project.FilePath);

            if (directory != null && !run.ProjectInventories.ContainsKey(directory))
            {
                var inventory = InputHash.Inventory(directory);
                run.ProjectInventories.Add(directory, inventory);
            }

            await AnalyzeProjectAsync(project, run, scan, projectProgress, cancellationToken);
        }

        foreach (var diagnostic in workspace.Diagnostics)
        {
            run.Issues.Add($"MSBuild {diagnostic.Kind} – {diagnostic.Message}");
        }

        clock.Restart();
        progress?.Report("Validating projects...");
        ProjectValidation.Validate(run, cancellationToken);

        if (run.Profile != null)
        {
            run.PresentationVariants = ArchitectureCheck.Analyze(
                workspace.CurrentSolution,
                run.Profile,
                run,
                cancellationToken);
        }
        else
        {
            run.Notes.Add("ARK-02 was not checked. Supply --profile to declare project roles.");
        }

        run.Timings.ValidationMs = clock.ElapsedMilliseconds;
    }

    internal static void RecordDocuments(Project project, AnalysisRun run)
    {
        var documents = project.Documents.Concat<TextDocument>(project.AdditionalDocuments)
            .Concat(project.AnalyzerConfigDocuments);

        foreach (var document in documents)
        {
            // An additional file may already have supplied the naming setting for this run.
            if (document.FilePath is { } path && !run.Inputs.ContainsKey(path))
            {
                var documentHash = InputHash.Read(path);
                run.Inputs.Add(path, documentHash);
            }
        }
    }

    private static async Task AnalyzeProjectAsync(
        Project project,
        AnalysisRun run,
        SourceScan scan,
        ProjectProgress? progress,
        CancellationToken cancellationToken)
    {
        if (project.Language != LanguageNames.CSharp || project.FilePath == null)
        {
            run.Issues.Add($"Unsupported project – {project.Name}");

            return;
        }

        var options = project.AnalyzerOptions.AnalyzerConfigOptionsProvider;
        options.GlobalOptions.TryGetValue("build_property.TargetFramework", out var framework);
        var variant = new Runs.ProjectInfo(project.FilePath, project.Name, framework, project.DocumentIds.Count);
        run.Projects.Add(variant);
        var projectHash = InputHash.Read(project.FilePath);
        run.Inputs.TryAdd(project.FilePath, projectHash);
        RecordDocuments(project, run);

        var clock = Stopwatch.StartNew();
        progress?.Compiling();
        var compilation = await project.GetCompilationAsync(cancellationToken);

        if (compilation == null || !compilation.References.Any() || project.DocumentIds.Count == 0)
        {
            run.Issues.Add($"Missing compilation, references or documents for {project.Name}.");

            return;
        }

        var diagnostics = await CompilationCheck.GetDiagnosticsAsync(project, compilation, cancellationToken);
        AnalysisRunner.RecordErrors(run, project.Name, diagnostics);
        run.Timings.CompilationMs += clock.ElapsedMilliseconds;
        clock.Restart();

        options.GlobalOptions.TryGetValue("build_property.RootNamespace", out var rootNamespace);
        ProjectReviews.Analyze(run, variant, compilation.Options);
        options.GlobalOptions.TryGetValue("build_property.EastGuardProjectOutputs", out var outputs);
        var projects = new ProjectAssemblies(compilation, outputs);
        var components = project.AdditionalDocuments
            .Where(d => d.FilePath?.EndsWith(".razor", StringComparison.OrdinalIgnoreCase) == true)
            .ToArray();
        var totalDocuments = components.Length + project.DocumentIds.Count;
        var currentDocument = 0;

        foreach (var component in components)
        {
            currentDocument++;
            progress?.CheckingDocuments(currentDocument, totalDocuments);
            var text = await component.GetTextAsync(cancellationToken);
            var paired = project.Documents.Any(d => d.FilePath == component.FilePath + ".cs");
            ComponentScan.Analyze(run, component.FilePath!, text, variant, paired, cancellationToken);
        }

        foreach (var document in project.Documents.OrderBy(d => d.FilePath, StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();
            currentDocument++;
            progress?.CheckingDocuments(currentDocument, totalDocuments);
            var root = await document.GetSyntaxRootAsync(cancellationToken);

            if (root is not CompilationUnitSyntax unit || document.FilePath == null)
            {
                run.Issues.Add($"Could not read {project.Name}/{document.Name}.");

                continue;
            }

            var model = compilation.GetSemanticModel(unit.SyntaxTree);
            var style = FileStyle.FromProject(options.GetOptions(unit.SyntaxTree));
            var input = new SourceInput(unit, variant, style, model, rootNamespace, projects);
            scan.Analyze(input, cancellationToken);
        }

        run.Timings.DocumentsMs += clock.ElapsedMilliseconds;
    }
}
