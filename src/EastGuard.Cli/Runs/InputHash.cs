using System.Security.Cryptography;
using System.Text;

namespace EastGuard.Cli.Runs;

internal static class InputHash
{
    public static string Read(string path)
    {
        using var stream = File.OpenRead(path);

        return Convert.ToHexString(SHA256.HashData(stream));
    }

    public static string GetStatus(AnalysisRun run)
    {
        if (run.Engine != AnalysisRun.GetEngine())
        {
            return "engineChanged";
        }

        try
        {
            foreach (var input in run.Inputs)
            {
                var actual = File.Exists(input.Key) ? Read(input.Key) : "";

                if (actual != input.Value)
                {
                    return "stale";
                }
            }

            foreach (var inventory in run.ProjectInventories)
            {
                if (Inventory(inventory.Key) != inventory.Value)
                {
                    return "stale";
                }
            }
        }
        catch (IOException)
        {
            return "unreadable";
        }
        catch (UnauthorizedAccessException)
        {
            return "unreadable";
        }

        // MSBuild may include new files or external conditions missing from the saved list.
        return run.Scope == "syntax" && run.Complete ? "unchanged" : "knownInputsOnly";
    }

    public static string Inventory(string directory)
    {
        var files = new List<string>();
        var pending = new Stack<DirectoryInfo>();
        pending.Push(new DirectoryInfo(directory));

        while (pending.TryPop(out var folder))
        {
            foreach (var entry in folder.EnumerateFileSystemInfos())
            {
                if (entry is DirectoryInfo child)
                {
                    if (child.Name is not ("bin" or "obj" or ".git" or ".vs") &&
                        !child.Attributes.HasFlag(FileAttributes.ReparsePoint))
                    {
                        pending.Push(child);
                    }

                    continue;
                }

                if (entry.Extension.ToLowerInvariant() is ".cs" or ".csproj" or ".props" or ".targets"
                    or ".editorconfig" or ".globalconfig" or ".razor" || entry.Name == "global.json")
                {
                    files.Add(entry.FullName);
                }
            }
        }

        files.Sort(StringComparer.Ordinal);
        var bytes = Encoding.UTF8.GetBytes(string.Join('\0', files));

        return Convert.ToHexString(SHA256.HashData(bytes));
    }
}
