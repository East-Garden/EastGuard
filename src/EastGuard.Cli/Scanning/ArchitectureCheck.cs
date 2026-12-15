using System.Text.Json;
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
        Dictionary<ProjectId, Node> graph;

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

        var origins = graph.Values
            .Where(node => node.Role == "presentation")
            .OrderBy(node => node.Path, StringComparer.Ordinal)
            .ThenBy(node => node.Project.Name, StringComparer.Ordinal)
            .ToArray();

        if (origins.Length == 0 || !graph.Values.Any(node => node.Role == "application"))
        {
            run.Notes.Add("ARK-02 was not checked. The graph needs both presentation and application roles.");

            return 0;
        }

        foreach (var origin in origins)
        {
            CheckReferences(origin, graph, run, cancellationToken);
        }

        return origins.Length;
    }

    private static Dictionary<ProjectId, Node> ReadGraph(
        Solution solution,
        string path,
        CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(path) ?? throw new InvalidDataException("Missing profile directory.");
        var roles = ReadRoles(path, directory);
        var unused = new HashSet<string>(roles.Keys, roles.Comparer);
        var graph = new Dictionary<ProjectId, Node>();

        foreach (var project in solution.Projects)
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
            graph.Add(project.Id, new Node(project, project.FilePath, relative, role));
        }

        if (unused.Count > 0)
        {
            throw new InvalidDataException($"Profile project missing from the workspace. {unused.First()}");
        }

        return graph;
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

    private static void CheckReferences(
        Node origin,
        Dictionary<ProjectId, Node> graph,
        AnalysisRun run,
        CancellationToken cancellationToken)
    {
        // Breadth-first traversal retains one shortest path per destination, even in a diamond.
        var previous = new Dictionary<ProjectId, Node> { [origin.Project.Id] = origin };
        var pending = new Queue<Node>();
        pending.Enqueue(origin);

        while (pending.TryDequeue(out var current))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var references = current.Project.ProjectReferences
                .Select(reference => graph[reference.ProjectId])
                .OrderBy(node => node.Path, StringComparer.Ordinal)
                .ThenBy(node => node.Project.Name, StringComparer.Ordinal);

            foreach (var next in references)
            {
                if (!previous.TryAdd(next.Project.Id, current))
                {
                    continue;
                }

                pending.Enqueue(next);

                if (next.Role == "application")
                {
                    run.Findings.Add(CreateFinding(origin, next, previous));
                }
            }
        }
    }

    private static Finding CreateFinding(Node origin, Node destination, Dictionary<ProjectId, Node> previous)
    {
        var path = new Stack<string>();
        var node = destination;

        while (node != origin)
        {
            path.Push(node.Relative);
            node = previous[node.Project.Id];
        }

        path.Push(origin.Relative);
        var options = origin.Project.AnalyzerOptions.AnalyzerConfigOptionsProvider;
        options.GlobalOptions.TryGetValue("build_property.TargetFramework", out var framework);

        return new Finding
        {
            Id = "EG0011",
            Rule = "ARK-02",
            Kind = "violation",
            Project = origin.Project.Name,
            ProjectPath = origin.Path,
            Framework = framework,
            File = origin.Path,
            Line = 1,
            Column = 1,
            Length = 0,
            Message = $"Presentation references an application implementation via {string.Join(" -> ", path)}."
        };
    }

    private sealed record Node(Project Project, string Path, string Relative, string Role);
}
