using System.Text.Json;
using EastGuard.Cli.Runs;
using Microsoft.Build.Evaluation;
using NuGet.Versioning;

namespace EastGuard.Cli.Scanning;

internal static class ProjectValidation
{
    // Roslyn can compile without restored packages when the code does not use any of their types.
    public static void Validate(AnalysisRun run, CancellationToken cancellationToken)
    {
        using var projects = new ProjectCollection();

        foreach (var variants in run.Projects.GroupBy(p => p.Path))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var project = projects.LoadProject(variants.Key);

            foreach (var reference in project.GetItems("ProjectReference"))
            {
                var path = reference.GetMetadataValue("FullPath");

                if (!File.Exists(path))
                {
                    run.Issues.Add($"Missing project reference – {path}");
                }
            }

            var frameworks = project.GetPropertyValue("TargetFrameworks")
                .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            if (frameworks.Length == 0)
            {
                frameworks = [project.GetPropertyValue("TargetFramework")];
            }

            foreach (var framework in frameworks)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (framework == "" || !variants.Any(v => v.Framework == framework))
                {
                    run.Issues.Add($"Cannot verify target framework {framework} for {variants.Key}.");

                    continue;
                }

                var properties = new Dictionary<string, string> { ["TargetFramework"] = framework };
                var evaluated = projects.LoadProject(variants.Key, properties, toolsVersion: null);
                ValidateRestore(evaluated, framework, run);
            }
        }
    }

    private static void ValidateRestore(Project project, string framework, AnalysisRun run)
    {
        foreach (var import in project.Imports)
        {
            var file = import.ImportedProject.FullPath;

            if (!run.Inputs.ContainsKey(file) && File.Exists(file))
            {
                var importHash = InputHash.Read(file);
                run.Inputs.Add(file, importHash);
            }
        }

        var path = project.GetPropertyValue("ProjectAssetsFile");
        var name = Path.GetFileName(project.FullPath);

        if (path.Length == 0 || !File.Exists(path))
        {
            run.Issues.Add($"Missing project.assets.json for {name}. Restore the project before analysis.");

            return;
        }

        run.Inputs[path] = InputHash.Read(path);
        using var stream = File.OpenRead(path);
        using var json = JsonDocument.Parse(stream);
        var assets = json.RootElement;
        var metadata = assets.GetProperty("project");
        var restored = metadata.GetProperty("restore").GetProperty("projectPath").GetString();

        if (!string.Equals(restored, project.FullPath, StringComparison.OrdinalIgnoreCase) ||
            !metadata.GetProperty("frameworks").TryGetProperty(framework, out var settings) ||
            !assets.GetProperty("targets").TryGetProperty(framework, out var target))
        {
            run.Issues.Add($"No matching restore for {name} targeting {framework}.");

            return;
        }

        if (assets.TryGetProperty("logs", out var logs))
        {
            foreach (var log in logs.EnumerateArray())
            {
                if (log.GetProperty("level").GetString() == "Error")
                {
                    run.Issues.Add($"{name} reported restore error {log.GetProperty("code").GetString()}.");
                }
            }
        }

        ValidateDependencies(project, settings, run);
        var folders = assets.GetProperty("packageFolders")
            .EnumerateObject()
            .Select(f => f.Name)
            .ToArray();
        var libraries = assets.GetProperty("libraries");

        foreach (var entry in target.EnumerateObject())
        {
            if (entry.Value.GetProperty("type").GetString() != "package")
            {
                continue;
            }

            var package = libraries.GetProperty(entry.Name).GetProperty("path").GetString();

            if (package == null || !folders.Any(f => Directory.Exists(Path.Combine(f, package))))
            {
                run.Issues.Add($"{name} is missing package {entry.Name}.");
            }
        }
    }

    private static void ValidateDependencies(Project project, JsonElement settings, AnalysisRun run)
    {
        var dependencies = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        var explicitPackages = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (settings.TryGetProperty("dependencies", out var packages))
        {
            foreach (var package in packages.EnumerateObject())
            {
                dependencies.Add(package.Name, package.Value.GetProperty("version").GetString());

                if (!package.Value.TryGetProperty("autoReferenced", out var automatic) || !automatic.GetBoolean())
                {
                    explicitPackages.Add(package.Name);
                }
            }
        }

        foreach (var item in project.GetItems("PackageReference"))
        {
            var id = item.EvaluatedInclude;
            explicitPackages.Remove(id);
            var version = item.GetMetadataValue("VersionOverride");

            if (version == "")
            {
                version = item.GetMetadataValue("Version");
            }

            if (version == "")
            {
                var central = project.GetItems("PackageVersion")
                    .FirstOrDefault(p => p.EvaluatedInclude.Equals(id, StringComparison.OrdinalIgnoreCase));
                version = central?.GetMetadataValue("Version") ?? "";
            }

            if (!dependencies.TryGetValue(id, out var actual) || actual == null ||
                !MatchesVersion(version, actual))
            {
                run.Issues.Add($"Restore {project.FullPath} for {id} {version}.");
            }
        }

        foreach (var removed in explicitPackages)
        {
            run.Issues.Add($"{project.FullPath} has an unmatched restored package {removed}.");
        }
    }

    private static bool MatchesVersion(string version, string actual)
    {
        return version == "" || VersionRange.TryParse(version, out var expected) &&
            VersionRange.TryParse(actual, out var restored) && expected.Equals(restored);
    }
}
