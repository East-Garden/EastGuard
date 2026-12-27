#:property PublishAot=false

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;

namespace EastGuard.Installation;

// Keep this file self-contained so the .NET 10 SDK can run it from standard input.
internal static class Install
{
    private const string Repository = "East-Garden/EastGuard";

    public static async Task<int> Main()
    {
        try
        {
            using var http = new HttpClient { MaxResponseContentBufferSize = 128 * 1024 * 1024 };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("EastGuard-Installer");
            var metadata = await http.GetStringAsync($"https://api.github.com/repos/{Repository}/releases/latest");
            using var release = JsonDocument.Parse(metadata);
            var root = release.RootElement;
            var tag = root.GetProperty("tag_name").GetString();

            if (root.GetProperty("draft").GetBoolean() || root.GetProperty("prerelease").GetBoolean()
                || tag is not ['v', ..] || !Version.TryParse(tag[1..], out var version)
                || version.Build < 0 || version.Revision >= 0 || tag != $"v{version}")
            {
                throw new InvalidDataException("Expected a stable EastGuard release tagged vMAJOR.MINOR.PATCH.");
            }

            var name = $"EastGuard.Cli.{version}.nupkg";
            var asset = root.GetProperty("assets").EnumerateArray()
                .Single(item => item.GetProperty("name").GetString() == name);
            var expected = asset.GetProperty("digest").GetString();
            var url = $"https://github.com/{Repository}/releases/download/{tag}/{name}";
            var package = await http.GetByteArrayAsync(url);
            var hash = SHA256.HashData(package);
            var digest = Convert.ToHexString(hash);

            if (!string.Equals(expected, $"sha256:{digest}", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException($"SHA-256 verification failed for {name}.");
            }

            return await InstallToolAsync(version, name, package);
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"EastGuard installation failed. {error.Message}");

            return 1;
        }
    }

    private static async Task<int> InstallToolAsync(Version version, string name, byte[] package)
    {
        var folder = Directory.CreateTempSubdirectory("eastguard-");

        try
        {
            var path = Path.Combine(folder.FullName, name);
            await File.WriteAllBytesAsync(path, package);
            var versionText = version.ToString();
            var start = new ProcessStartInfo("dotnet")
            {
                WorkingDirectory = folder.FullName,
                ArgumentList =
                {
                    "tool", "install", "--global", "EastGuard.Cli",
                    "--version", versionText, "--source", folder.FullName
                }
            };
            start.Environment["NUGET_PACKAGES"] = Path.Combine(folder.FullName, "cache");
            using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start dotnet.");
            await process.WaitForExitAsync();

            return process.ExitCode;
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}
