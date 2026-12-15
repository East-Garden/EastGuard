using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace EastGuard.Cli.Runs;

internal sealed class RunStore(string directory)
{
    public static string DefaultDirectory()
    {
        var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var key = SHA256.HashData(Encoding.UTF8.GetBytes(Environment.CurrentDirectory));

        return Path.Combine(root, "EastGuard", Convert.ToHexString(key)[..16]);
    }

    public string Save(AnalysisRun run)
    {
        Directory.CreateDirectory(directory);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(run, JsonSerializerOptions.Web);
        var digest = Convert.ToHexString(SHA256.HashData(bytes));
        var id = $"{DateTime.UtcNow:yyyyMMddHHmmssfffffff}-{digest[..16]}";
        var temporary = Path.Combine(directory, $"{Guid.NewGuid():N}.tmp");

        File.WriteAllBytes(temporary, bytes);
        File.Move(temporary, Path.Combine(directory, id + ".eastguard.json"));

        return id;
    }

    public SavedRun? FindLatest()
    {
        if (!Directory.Exists(directory))
        {
            return null;
        }

        var path = Directory.EnumerateFiles(directory, "*.eastguard.json")
            .Max(StringComparer.Ordinal);

        if (path == null)
        {
            return null;
        }

        var id = Path.GetFileName(path)[..^".eastguard.json".Length];

        return Read(id);
    }

    public SavedRun Get(string id)
    {
        if (id == "latest")
        {
            return FindLatest() ?? throw new FileNotFoundException("No saved run in " + directory);
        }

        return Read(id);
    }

    private SavedRun Read(string id)
    {
        if (id.Length != 38 || id[21] != '-' || !id[..21].All(char.IsAsciiDigit) || !id[22..].All(char.IsAsciiHexDigit))
        {
            throw new ArgumentException("Invalid run ID.");
        }

        var bytes = File.ReadAllBytes(Path.Combine(directory, id + ".eastguard.json"));
        var digest = Convert.ToHexString(SHA256.HashData(bytes));

        if (id[22..] != digest[..16])
        {
            throw new InvalidDataException("Corrupt saved run. Run analyze with --full.");
        }

        var run = JsonSerializer.Deserialize<AnalysisRun>(bytes, JsonSerializerOptions.Web);

        if (run == null || run.Schema != AnalysisRun.Format)
        {
            throw new InvalidDataException("Unknown result format. Run analyze with --full.");
        }

        return new SavedRun(id, run);
    }
}

internal sealed record SavedRun(string Id, AnalysisRun Run);
