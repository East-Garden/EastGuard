using System.Text.Json;
using EastGuard.Cli.Runs;
using Microsoft.CodeAnalysis;

namespace EastGuard.Cli.Scanning;

internal sealed record ProjectRoleProfile(string FilePath, bool Generate)
{
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerOptions.Web)
    {
        WriteIndented = true
    };

    public static async Task<ProjectRoleProfile?> SelectAsync(
        Options options,
        ProfilePrompt? prompt,
        CancellationToken cancellationToken)
    {
        if (options.Profile != null)
        {
            return new ProjectRoleProfile(Path.GetFullPath(options.Profile), Generate: false);
        }

        var target = Path.GetFullPath(options.Argument);
        var extension = Path.GetExtension(target).ToLowerInvariant();

        if (extension is not (".csproj" or ".sln" or ".slnx"))
        {
            return null;
        }

        var path = target + ".egsettings.json";
        string[] candidates = [path, target + ".egsettings", target + ".eastguard.json"];
        var existing = candidates.FirstOrDefault(File.Exists);

        if (existing != null)
        {
            return new ProjectRoleProfile(existing, Generate: false);
        }

        if (options.Json || prompt == null || !File.Exists(target))
        {
            return null;
        }

        var confirmed = await prompt.ConfirmAsync(path, cancellationToken);

        return confirmed ? new ProjectRoleProfile(path, Generate: true) : null;
    }

    public async Task CreateAsync(Solution solution, AnalysisRun run, CancellationToken cancellationToken)
    {
        try
        {
            var created = await WriteAsync(solution, cancellationToken);
            run.Profile = FilePath;

            if (created)
            {
                run.Notes.Add($"Created project roles profile at {FilePath}. Review the inferred roles.");
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            run.Issues.Add($"Could not create project roles profile at {FilePath}. {exception.Message}");
        }
    }

    private async Task<bool> WriteAsync(Solution solution, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (File.Exists(FilePath))
        {
            return false;
        }

        var directory = Path.GetDirectoryName(FilePath) ?? throw new InvalidDataException("Missing profile directory.");
        var roles = InferRoles(solution, directory, cancellationToken);
        var json = JsonSerializer.Serialize(new { Projects = roles }, _jsonOptions);
        var temporary = FilePath + $".{Guid.NewGuid():N}.tmp";

        try
        {
            await File.WriteAllTextAsync(temporary, json + Environment.NewLine, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporary, FilePath);
        }
        catch (IOException) when (File.Exists(FilePath))
        {
            // A profile created while this run was loading the workspace takes precedence.
            return false;
        }
        finally
        {
            if (File.Exists(temporary))
            {
                File.Delete(temporary);
            }
        }

        return true;
    }

    private static Dictionary<string, string> InferRoles(
        Solution solution,
        string directory,
        CancellationToken cancellationToken)
    {
        var comparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
        var paths = solution.Projects
            .Select(project => project.FilePath ?? throw new InvalidDataException($"Missing path for {project.Name}."))
            .Distinct(comparer)
            .Order(StringComparer.Ordinal)
            .ToArray();
        var suffixes = paths.Select(GetSuffix);
        var hasPresentation = suffixes.Any(IsPresentation);
        var roles = new Dictionary<string, string>(comparer);

        foreach (var path in paths)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var relative = Path.GetRelativePath(directory, path).Replace('\\', '/');

            if (Path.IsPathRooted(relative))
            {
                throw new InvalidDataException($"Project {path} cannot be expressed relative to the profile.");
            }

            var suffix = GetSuffix(path);
            var role = InferRole(suffix, hasPresentation);
            roles.Add(relative, role);
        }

        return roles;
    }

    private static string GetSuffix(string path)
    {
        var name = Path.GetFileNameWithoutExtension(path);

        return name[(name.LastIndexOf('.') + 1)..].ToUpperInvariant();
    }

    private static bool IsPresentation(string suffix)
    {
        return suffix is "PRESENTATION" or "UI" or "VIEWS";
    }

    private static string InferRole(string suffix, bool hasPresentation)
    {
        if (IsPresentation(suffix))
        {
            return "presentation";
        }

        return suffix switch
        {
            "APPLICATION" or "APPLICATIONSERVICES" => "application",
            "WEB" when !hasPresentation => "presentation",
            "WEB" or "HOST" or "APPHOST" or "STARTUP" or "WORKER" or "MAILHANDLER" => "startup",
            _ => "other"
        };
    }
}
