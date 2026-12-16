using System.Text.Json;
using EastGuard.Analysis.Rules;
using EastGuard.Cli.Runs;
using Microsoft.CodeAnalysis;

namespace EastGuard.Cli.Scanning;

internal static class ArchitectureCheck
{
    public static int Analyze(
        Solution solution,
        string profilePath,
        AnalysisRun run,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArchitectureGraph graph;

        try
        {
            var path = Path.GetFullPath(profilePath);
            run.Inputs[path] = InputHash.Read(path);
            graph = ReadGraph(solution, path, cancellationToken);
        }
        catch (InvalidDataException exception)
        {
            run.Issues.Add($"ARK-02 could not check the project graph. {exception.Message}");

            return 0;
        }
        catch (JsonException exception)
        {
            run.Issues.Add($"ARK-02 requires valid profile JSON. Check line {exception.LineNumber + 1}.");

            return 0;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            run.Issues.Add($"ARK-02 could not read the profile or its paths. {profilePath}");

            return 0;
        }

        run.ArchitectureGraph = graph;
        var origins = graph.Projects.Count(project => project.Role == "presentation");

        if (origins == 0 || !graph.Projects.Any(project => project.Role == "application"))
        {
            run.Notes.Add("ARK-02 was not checked. The graph needs both presentation and application roles.");

            return 0;
        }

        for (var index = 0; index < graph.Projects.Count; index++)
        {
            var origin = graph.Projects[index];

            foreach (var route in graph.FindApplicationRoutes(index, cancellationToken))
            {
                run.Findings.Add(new Finding
                {
                    Id = "EG0011",
                    Rule = "ARK-02",
                    Kind = "violation",
                    Project = origin.Name,
                    ProjectPath = origin.Path,
                    Framework = origin.Framework,
                    File = origin.Path,
                    Line = 1,
                    Column = 1,
                    Length = 0,
                    Message = "Presentation references an application implementation" + route
                });
            }
        }

        return origins;
    }

    private static ArchitectureGraph ReadGraph(
        Solution solution,
        string path,
        CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(path) ?? throw new InvalidDataException("Missing profile directory.");
        var roles = ReadRoles(path, directory);
        var unused = new HashSet<string>(roles.Keys, roles.Comparer);
        var projects = solution.Projects.OrderBy(project => project.FilePath, StringComparer.Ordinal)
            .ThenBy(project => project.Name, StringComparer.Ordinal)
            .ToArray();
        var indexes = projects.Select((project, index) => KeyValuePair.Create(project.Id, index))
            .ToDictionary(pair => pair.Key, pair => pair.Value);
        var graph = new List<ArchitectureProject>(projects.Length);

        foreach (var project in projects)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (project.FilePath == null || !roles.TryGetValue(project.FilePath, out var role))
            {
                throw new InvalidDataException($"Missing project role for {project.FilePath ?? project.Name}.");
            }

            if (project.AllProjectReferences.Any(r => !solution.ContainsProject(r.ProjectId)))
            {
                throw new InvalidDataException($"Unresolved project reference in {project.FilePath}.");
            }

            // One role covers all target variants, but each variant has its own outgoing edges.
            unused.Remove(project.FilePath);
            var relative = Path.GetRelativePath(directory, project.FilePath).Replace('\\', '/');
            var options = project.AnalyzerOptions.AnalyzerConfigOptionsProvider;
            options.GlobalOptions.TryGetValue("build_property.TargetFramework", out var framework);
            var references = project.ProjectReferences.Select(reference => indexes[reference.ProjectId])
                .Order()
                .ToArray();
            graph.Add(new ArchitectureProject(project.FilePath, project.Name, framework, relative, role, references));
        }

        if (unused.Count > 0)
        {
            throw new InvalidDataException($"Profile project missing from the workspace. {unused.First()}");
        }

        return new ArchitectureGraph(graph);
    }

    private static Dictionary<string, string> ReadRoles(string path, string directory)
    {
        var options = new JsonDocumentOptions { AllowDuplicateProperties = false };
        using var profile = JsonDocument.Parse(File.ReadAllText(path), options);
        var root = profile.RootElement;

        if (root.ValueKind != JsonValueKind.Object || root.GetPropertyCount() != 1 ||
            !root.TryGetProperty("projects", out var projects) || projects.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidDataException("Expected a single 'projects' object mapping relative paths to roles.");
        }

        var comparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
        var roles = new Dictionary<string, string>(comparer);

        foreach (var entry in projects.EnumerateObject())
        {
            var relative = entry.Name.Replace('\\', Path.DirectorySeparatorChar);

            if (string.IsNullOrWhiteSpace(relative) || Path.IsPathRooted(relative))
            {
                throw new InvalidDataException($"Expected a relative project path. {entry.Name}");
            }

            var role = entry.Value.ValueKind == JsonValueKind.String ? entry.Value.GetString() : null;

            if (role is not ("presentation" or "application" or "startup" or "other"))
            {
                throw new InvalidDataException($"Invalid project role for {entry.Name}.");
            }

            if (!roles.TryAdd(Path.GetFullPath(relative, directory), role))
            {
                throw new InvalidDataException($"Duplicate project mapping for {entry.Name}.");
            }
        }

        return roles;
    }
}
