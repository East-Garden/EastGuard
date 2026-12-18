namespace EastGuard.Cli;

internal static class AnalysisTarget
{
    /// <exception cref="ArgumentException">The folder has no unique solution or fallback project.</exception>
    public static string Discover(string directory)
    {
        var solutions = new List<string>();
        var projects = new List<string>();

        foreach (var path in Directory.EnumerateFiles(directory))
        {
            var extension = Path.GetExtension(path).ToLowerInvariant();

            if (extension is ".sln" or ".slnx")
            {
                solutions.Add(path);
            }
            else if (extension == ".csproj")
            {
                projects.Add(path);
            }
        }

        var candidates = solutions.Count > 0 ? solutions : projects;

        if (candidates.Count == 0)
        {
            throw new ArgumentException(
                "No .sln, .slnx or .csproj file found in the current folder. Run eastguard analyze <path>.");
        }

        if (candidates.Count > 1)
        {
            var names = candidates.Select(Path.GetFileName)
                .Order(StringComparer.Ordinal);
            var choices = string.Join(", ", names);

            throw new ArgumentException(
                $"Multiple matches in the current folder ({choices}). Run eastguard analyze <path>.");
        }

        return candidates[0];
    }
}
