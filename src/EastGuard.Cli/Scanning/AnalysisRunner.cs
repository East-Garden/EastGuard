using System.Diagnostics;
using EastGuard.Analysis;
using EastGuard.Analysis.Rules;
using EastGuard.Cli.Runs;
using Microsoft.Build.Locator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace EastGuard.Cli.Scanning;

internal static class AnalysisRunner
{
    public static async Task<AnalysisRun> AnalyzeAsync(
        Options options,
        AnalysisRun? previous,
        IProgress<string>? progress,
        ProjectRoleProfile? profile,
        CancellationToken cancellationToken)
    {
        var clock = Stopwatch.StartNew();
        var target = options.Argument;
        var extension = Path.GetExtension(target).ToLowerInvariant();
        var standalone = extension is ".cs" or ".razor";
        progress?.Report(standalone ? "Analyzing file..." : "Loading workspace...");

        var run = new AnalysisRun
        {
            Target = Path.GetFullPath(target),
            Profile = profile is { Generate: false } ? profile.FilePath : null,
            Scope = standalone ? "syntax" : "workspace"
        };

        try
        {
            var scan = new SourceScan(run, previous);
            run.Inputs[run.Target] = InputHash.Read(run.Target);

            if (standalone)
            {
                if (options.ExperimentalNaming == true)
                {
                    run.Notes.Add("Experimental naming requires project symbols. Analyze a project or solution.");
                }

                if (run.Profile != null)
                {
                    run.Issues.Add("A project profile requires a project or solution.");
                }

                if (extension == ".razor")
                {
                    var content = await File.ReadAllTextAsync(run.Target, cancellationToken);
                    var text = SourceText.From(content);
                    var companion = run.Target + ".cs";
                    run.Inputs[companion] = File.Exists(companion) ? InputHash.Read(companion) : "";
                    ComponentScan.Analyze(run, run.Target, text, null, File.Exists(companion), cancellationToken);
                }
                else
                {
                    AnalyzeFile(run, scan, cancellationToken);
                }
            }
            else if (extension is ".csproj" or ".sln" or ".slnx")
            {
                run.ExperimentalNaming = NamingConfiguration.Resolve(run, options.ExperimentalNaming,
                    Environment.GetEnvironmentVariable(NamingSettings.EnvironmentKey));

                if (run.ExperimentalNaming)
                {
                    run.Notes.Add("Experimental naming is enabled. These review questions require human judgment.");
                }

                if (!MSBuildLocator.IsRegistered)
                {
                    run.SdkPath = MSBuildLocator.RegisterDefaults().MSBuildPath;
                }

                await WorkspaceScan.AnalyzeAsync(run, scan, progress, profile, cancellationToken);
            }
            else
            {
                run.Issues.Add("Choose a .cs, .razor, .csproj, .sln or .slnx file.");
            }

            if (!run.Files.Any(f => f.Rules.Length > 0))
            {
                run.Issues.Add("No eligible documents could be analyzed.");
            }

            progress?.Report("Verifying inputs...");

            if (InputHash.GetStatus(run) is "stale" or "unreadable")
            {
                run.Issues.Add("Inputs changed or became unreadable during analysis. Run again.");
            }

            if (run.Complete && options.AnalyzerGraph != null)
            {
                ExportGraph(run, options.AnalyzerGraph, cancellationToken);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Keep unexpected loading failures visible as incomplete runs in the history.
            run.Issues.Add($"Analysis stopped. {exception.GetType().Name} – {exception.Message}");
        }

        run.Milliseconds = clock.ElapsedMilliseconds;

        return run;
    }

    public static void RecordErrors(AnalysisRun run, string project, IEnumerable<Diagnostic> diagnostics)
    {
        var errors = diagnostics
            .Where(d => !d.IsSuppressed)
            .Where(d => d.Severity == DiagnosticSeverity.Error ||
                d.Id is "CS8784" or "CS8785" or "CS8032" or "CS9057" or "AD0001")
            .ToArray();

        foreach (var error in errors.Take(10))
        {
            var location = error.Location.GetLineSpan();
            run.Issues.Add($"{project} {location.Path}({location.StartLinePosition.Line + 1}) {error.Id}");
        }

        if (errors.Length > 10)
        {
            run.Issues.Add($"{project} has {errors.Length - 10} additional errors.");
        }
    }

    private static void ExportGraph(AnalysisRun run, string outputPath, CancellationToken cancellationToken)
    {
        if (run.ArchitectureGraph == null)
        {
            run.Issues.Add("--analyzer-graph requires a complete project or solution analysis with a role profile.");

            return;
        }

        cancellationToken.ThrowIfCancellationRequested();
        var path = Path.GetFullPath(outputPath);
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        if (string.Equals(path, run.Profile, comparison))
        {
            run.Issues.Add("--analyzer-graph requires a path different from the role profile.");

            return;
        }

        var content = ArchitectureGraphFile.Write(run.ArchitectureGraph);

        if (!File.Exists(path) || File.ReadAllText(path) != content)
        {
            var temporary = Path.Combine(Path.GetDirectoryName(path)!, $"{Guid.NewGuid():N}.tmp");

            try
            {
                File.WriteAllText(temporary, content);
                cancellationToken.ThrowIfCancellationRequested();
                File.Move(temporary, path, overwrite: true);
            }
            finally
            {
                File.Delete(temporary);
            }
        }

        run.Notes.Add($"Analyzer project graph written to {path}.");
    }

    private static void AnalyzeFile(AnalysisRun run, SourceScan scan, CancellationToken cancellationToken)
    {
        run.Notes.Add("Standalone file. C# syntax only with default settings, no project symbols or LINQ-05.");
        var style = SingleFileStyle.Load(run);
        using var stream = File.OpenRead(run.Target);
        var text = SourceText.From(stream);
        var tree = CSharpSyntaxTree.ParseText(text, path: run.Target, cancellationToken: cancellationToken);
        RecordErrors(run, "", tree.GetDiagnostics(cancellationToken));
        var root = (CompilationUnitSyntax)tree.GetRoot(cancellationToken);
        scan.Analyze(new SourceInput(root, null, style, null), cancellationToken);
    }
}
