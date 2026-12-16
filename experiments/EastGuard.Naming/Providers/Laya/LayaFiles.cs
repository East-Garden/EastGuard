using System.Security.Cryptography;
using System.Text;

namespace EastGuard.Naming.Providers.Laya;

internal static class LayaFiles
{
    private const string Checkpoint = "ed6524f5ce8961e6b8dbd25004fa9b8ac8e80ec5";
    private const string Tokenizer = "tokenizer/tokenizer.json";
    private const string StrippedHash = "e7f71e458aa4741aef20d6d8ae7b307c3127b81d113b03c65713ffbcf90c89d6";

    // The exported graph and its sidecar are specific to the local exporter.
    private static readonly Dictionary<string, string?> Required = new()
    {
        ["model.onnx"] = null,
        ["model.onnx.data"] = null,
        [Tokenizer] = "609d8f4c067cd3950f88594c5a802616cea245823836ef5848ee4fc40aab5b6f",
        ["rl_agent_config.json"] = "25061739243b617ad88d1219ba6f8a9c86c5881ca28df024fa2d9b3b2fcc30c6",
        ["tokenizer/tokenizer_config.json"] = "6c6b2d8e3c84ce0e671c129cd6b374b235d6f9863042a5836358d00a89bbb5a1"
    };

    public static string Verify(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory) || directory.Contains("://") ||
            directory.StartsWith(@"\\") || directory.StartsWith("//") || !Directory.Exists(directory))
        {
            throw new InvalidDataException("Supply a local Laya multilingual model directory.");
        }

        var path = Path.Combine(directory, "SHA256SUMS");

        if (!File.Exists(path))
        {
            throw new InvalidDataException("Missing Laya SHA256SUMS. Repeat model setup.");
        }

        var expected = new Dictionary<string, string>();

        foreach (var line in File.ReadLines(path))
        {
            if (line.Length < 67 || line[64..66] != "  " || !Required.ContainsKey(line[66..]) ||
                !expected.TryAdd(line[66..], line[..64].ToLowerInvariant()))
            {
                throw new InvalidDataException("Invalid Laya SHA256SUMS. Repeat model setup.");
            }
        }

        foreach (var (name, pinned) in Required)
        {
            var file = Path.Combine(directory, name);

            if (!expected.TryGetValue(name, out var checksum) || !File.Exists(file) || new FileInfo(file).Length == 0)
            {
                throw new InvalidDataException($"Missing Laya file or checksum for {name}.");
            }

            if (Digest(file) != checksum || pinned != null && checksum != pinned)
            {
                throw new InvalidDataException($"Laya checksum or checkpoint mismatch for {name}.");
            }
        }

        VerifyCaches(directory);

        return $"multilingual/{Checkpoint}/sha256:{Digest(path)}";
    }

    public static void VerifyCaches(string directory)
    {
        // This SDK reuses a post-processor-free copy based only on size and timestamp.
        var source = Path.GetFullPath(Path.Combine(directory, Tokenizer));
        var key = SHA256.HashData(Encoding.UTF8.GetBytes(source));
        var fallback = Path.Combine(Path.GetTempPath(), "laya", Convert.ToHexStringLower(key.AsSpan(0, 4)));

        foreach (var folder in new[] { Path.GetDirectoryName(source)!, fallback })
        {
            var cached = Path.Combine(folder, "tokenizer.nopost.json");

            if (File.Exists(cached) && Digest(cached) != StrippedHash)
            {
                throw new InvalidDataException("Mismatched Laya tokenizer cache. Repeat setup in a clean directory.");
            }
        }
    }

    private static string Digest(string file)
    {
        using var stream = File.OpenRead(file);

        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }
}
