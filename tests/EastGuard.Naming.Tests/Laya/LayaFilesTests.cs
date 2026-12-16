using System.Security.Cryptography;
using EastGuard.Naming.Providers.Laya;

namespace EastGuard.Naming.Tests.Laya;

public sealed class LayaFilesTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("eastguard-laya-").FullName;

    [Fact]
    public void RequiresAnExplicitLocalModelAndManifest()
    {
        Assert.Throws<InvalidDataException>(() => LayaFiles.Verify(""));
        Assert.Throws<InvalidDataException>(() => LayaFiles.Verify("https://example.invalid/model"));
        Assert.Throws<InvalidDataException>(() => LayaFiles.Verify(_root));
        File.WriteAllText(Path.Combine(_root, "SHA256SUMS"), "");

        Assert.Throws<InvalidDataException>(() => LayaFiles.Verify(_root));
    }

    [Fact]
    public void ChecksExportBeforeModelInitialization()
    {
        File.WriteAllText(Path.Combine(_root, "model.onnx"), "bad");
        File.WriteAllText(Path.Combine(_root, "SHA256SUMS"), new string('0', 64) + "  model.onnx");
        var error = Assert.Throws<InvalidDataException>(() => LayaFiles.Verify(_root));

        Assert.Contains("mismatch for model.onnx", error.Message);
    }

    [Fact]
    public void RefusesStaleDerivedTokenizer()
    {
        var folder = Directory.CreateDirectory(Path.Combine(_root, "tokenizer"));
        File.WriteAllText(Path.Combine(folder.FullName, "tokenizer.nopost.json"), "stale");

        Assert.Throws<InvalidDataException>(() => LayaFiles.VerifyCaches(_root));
    }

    [Fact]
    public void RefusesTokenizerFromAnotherCheckpointEvenIfListedInManifest()
    {
        var checksum = Convert.ToHexString(SHA256.HashData("other"u8));
        Directory.CreateDirectory(Path.Combine(_root, "tokenizer"));

        foreach (var file in new[] { "model.onnx", "model.onnx.data", "tokenizer/tokenizer.json" })
        {
            File.WriteAllText(Path.Combine(_root, file), "other");
            File.AppendAllText(Path.Combine(_root, "SHA256SUMS"), $"{checksum}  {file}\n");
        }

        var error = Assert.Throws<InvalidDataException>(() => LayaFiles.Verify(_root));

        Assert.Contains("mismatch for tokenizer/tokenizer.json", error.Message);
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);
}
