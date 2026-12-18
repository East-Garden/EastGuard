using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json.Serialization;
using NuGet.Versioning;

namespace EastGuard.Cli.Updates;

internal sealed class GitHubReleaseClient(HttpClient http, bool standalone) : IReleaseClient
{
    private const string Repository = "East-Garden/EastGuard";
    private const string Latest = $"https://api.github.com/repos/{Repository}/releases/latest";

    public static HttpClient CreateHttpClient()
    {
        var http = new HttpClient { MaxResponseContentBufferSize = 128 * 1024 * 1024 };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("EastGuard.Cli");

        return http;
    }

    public async Task<CliRelease> GetLatestAsync(CancellationToken cancellationToken)
    {
        var release = await http.GetFromJsonAsync<Release>(Latest, cancellationToken);

        if (release == null || release.Draft || release.Prerelease || release.Tag == null
            || !release.Tag.StartsWith('v') || !NuGetVersion.TryParse(release.Tag[1..], out var version)
            || version.IsPrerelease || version.Revision != 0 || release.Tag != $"v{version.ToNormalizedString()}")
        {
            throw new InvalidDataException("Expected a stable EastGuard release tagged vMAJOR.MINOR.PATCH.");
        }

        var suffix = standalone ? "win-x64.exe" : "nupkg";
        var name = $"EastGuard.Cli.{version.ToNormalizedString()}.{suffix}";
        var assets = release.Assets?.Where(a => a?.Name == name)
            .ToArray();
        var digest = assets is [Asset asset] ? asset.Digest : null;

        if (digest == null || !digest.StartsWith("sha256:", StringComparison.Ordinal)
            || digest.Length != 71 || !digest[7..].All(char.IsAsciiHexDigit))
        {
            throw new InvalidDataException($"The release lacks a verified asset for {name}.");
        }

        return new CliRelease(version, name, digest[7..]);
    }

    public async Task DownloadAsync(CliRelease release, string destination, CancellationToken cancellationToken)
    {
        var tag = $"v{release.Version.ToNormalizedString()}";
        var url = $"https://github.com/{Repository}/releases/download/{tag}/{release.FileName}";
        var bytes = await http.GetByteArrayAsync(url, cancellationToken);
        var digest = Convert.ToHexString(SHA256.HashData(bytes));

        if (!digest.Equals(release.Digest, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("The EastGuard download failed SHA-256 verification.");
        }

        await using var file = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await file.WriteAsync(bytes, cancellationToken);
    }

    private sealed record Release(
        [property: JsonPropertyName("tag_name")] string? Tag,
        bool Draft,
        bool Prerelease,
        Asset?[]? Assets);

    private sealed record Asset(string Name, string? Digest);
}
