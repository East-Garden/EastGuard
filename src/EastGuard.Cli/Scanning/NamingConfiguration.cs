using EastGuard.Analysis;
using EastGuard.Cli.Runs;

namespace EastGuard.Cli.Scanning;

internal static class NamingConfiguration
{
    public static bool Resolve(AnalysisRun run, bool? commandLine, string? environment)
    {
        if (commandLine.HasValue)
        {
            return commandLine.Value;
        }

        if (!string.IsNullOrEmpty(environment))
        {
            return NamingSettings.ParseSwitch(environment) ?? throw new InvalidDataException(
                $"Set {NamingSettings.EnvironmentKey} to true, false, 1 or 0.");
        }

        foreach (var path in Candidates(run.Target))
        {
            if (!File.Exists(path))
            {
                // A new, closer configuration must invalidate the saved result too.
                run.Inputs[path] = "";

                continue;
            }

            run.Inputs[path] = InputHash.Read(path);

            return NamingSettings.ReadConfig(File.ReadAllText(path)) ?? throw new InvalidDataException(
                $"Invalid {path}. Expected a JSON object with a Boolean experimentalNaming setting.");
        }

        return false;
    }

    private static IEnumerable<string> Candidates(string target)
    {
        yield return target + NamingSettings.FileName;

        for (var folder = new FileInfo(target).Directory; folder != null; folder = folder.Parent)
        {
            yield return Path.Combine(folder.FullName, NamingSettings.FileName);
        }
    }
}
