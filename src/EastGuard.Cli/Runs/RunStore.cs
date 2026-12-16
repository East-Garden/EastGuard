using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace EastGuard.Cli.Runs;

internal sealed class RunStore(string directory)
{
    private const string RunSuffix = ".eastguard.json";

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
        File.Move(temporary, Path.Combine(directory, id + RunSuffix));

        return id;
    }

    public SavedRun? FindLatest()
    {
        if (!Directory.Exists(directory))
        {
            return null;
        }

        var id = Directory.EnumerateFiles(directory, "*" + RunSuffix)
            .Select(path => Path.GetFileName(path)[..^RunSuffix.Length])
            .Where(IsRunId)
            .Max(StringComparer.Ordinal);

        return id == null ? null : Read(id);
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
        if (!IsRunId(id))
        {
            throw new ArgumentException("Invalid run ID.");
        }

        var bytes = File.ReadAllBytes(Path.Combine(directory, id + RunSuffix));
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

    private static bool IsRunId(string id)
    {
        return id.Length == 38 && id[21] == '-' && id[..21].All(char.IsAsciiDigit) && id[22..].All(char.IsAsciiHexDigit);
    }
}

internal sealed record SavedRun(string Id, AnalysisRun Run);
