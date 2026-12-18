using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EastGuard.Cli;
using EastGuard.Cli.Updates;
using NuGet.Versioning;

namespace EastGuard.Tests;

public sealed class UpdateTests : IDisposable
{
    private const string Package = "EastGuard.Cli.1.10.0.nupkg";
    private const string Executable = "EastGuard.Cli.1.10.0.win-x64.exe";
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("EastGuard-");

    [Theory]
    [InlineData("update --check --check")]
    [InlineData("update --full")]
    [InlineData("update another-tool")]
    [InlineData("version --check")]
    [InlineData("analyze File.cs --check")]
    public void Parse_InvalidUpdateOption_RejectsRequest(string arguments)
    {
        Assert.Throws<ArgumentException>(() => Options.Parse(arguments.Split(' ')));
    }

    [Theory]
    [InlineData("1.9.9", true)]
    [InlineData("1.10.0-rc.2", true)]
    [InlineData("1.10.0+build", false)]
    [InlineData("2.0.0", false)]
    public async Task RunAsync_CheckOnly_ComparesStableReleaseWithoutDownloading(string current, bool expected)
    {
        var installation = new CliInstallation(NuGetVersion.Parse(current), _folder.FullName, null);
        var metadata = Metadata(Package);
        var handler = new ReleaseHandler(metadata);
        using var http = new HttpClient(handler);
        var client = new GitHubReleaseClient(http, standalone: false);
        var options = Options.Parse(["update", "--check", "--json"]);
        using var output = new StringWriter();

        var code = await UpdateCommand.RunAsync(options, output, installation, client, CancellationToken.None);

        Assert.Equal(0, code);
        using var result = JsonDocument.Parse(output.ToString());
        Assert.Equal(expected, result.RootElement.GetProperty("updateAvailable").GetBoolean());
        Assert.False(result.RootElement.GetProperty("updated").GetBoolean());
        Assert.Equal("1.10.0", result.RootElement.GetProperty("latestVersion").GetString());
        Assert.Single(handler.Requests);
    }

    [Theory]
    [InlineData("v1.10.0-rc.1", false, false)]
    [InlineData("v1.10.0", true, false)]
    [InlineData("v1.10.0", false, true)]
    [InlineData("v1.10.0.1", false, false)]
    [InlineData("v1.10", false, false)]
    [InlineData("v1.10.0/../other", false, false)]
    public async Task GetLatestAsync_UnstableOrMalformedRelease_RejectsMetadata(string tag, bool draft, bool prerelease)
    {
        var metadata = Metadata(Package, tag, draft, prerelease);
        using var http = new HttpClient(new ReleaseHandler(metadata));
        var client = new GitHubReleaseClient(http, standalone: false);

        await Assert.ThrowsAsync<InvalidDataException>(() => client.GetLatestAsync(CancellationToken.None));
    }

    [Theory]
    [InlineData("EastGuard.Analyzers.1.10.0.nupkg")]
    [InlineData(Executable)]
    [InlineData("EastGuard.Cli.1.9.0.nupkg")]
    public async Task GetLatestAsync_WrongAsset_RejectsMetadata(string name)
    {
        var metadata = Metadata(name);
        using var http = new HttpClient(new ReleaseHandler(metadata));
        var client = new GitHubReleaseClient(http, standalone: false);

        await Assert.ThrowsAsync<InvalidDataException>(() => client.GetLatestAsync(CancellationToken.None));
    }

    [Fact]
    public async Task RunAsync_UnsupportedInstall_RefusesBeforeDownload()
    {
        var installation = new CliInstallation(new NuGetVersion(1, 0, 0), null, null);
        var metadata = Metadata(Package);
        var handler = new ReleaseHandler(metadata);
        using var http = new HttpClient(handler);
        var client = new GitHubReleaseClient(http, standalone: false);
        var options = Options.Parse(["update"]);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            UpdateCommand.RunAsync(options, TextWriter.Null, installation, client, CancellationToken.None));

        Assert.Single(handler.Requests);
    }

    [Theory]
    [InlineData("1.10.0")]
    [InlineData("1.11.0")]
    public async Task RunAsync_NoNewerRelease_DoesNotDownloadOrReplace(string current)
    {
        var path = Path.Combine(_folder.FullName, "cli");
        var installation = new CliInstallation(NuGetVersion.Parse(current), null, path);
        var metadata = Metadata(Executable);
        var handler = new ReleaseHandler(metadata);
        using var http = new HttpClient(handler);
        var client = new GitHubReleaseClient(http, standalone: true);
        var options = Options.Parse(["update"]);

        var code = await UpdateCommand.RunAsync(options, TextWriter.Null, installation, client, CancellationToken.None);

        Assert.Equal(0, code);
        Assert.Single(handler.Requests);
        Assert.Empty(_folder.GetFileSystemInfos());
    }

    [Fact]
    public async Task RunAsync_VerifiedExecutable_ReplacesOnlyRunningPath()
    {
        var path = Path.Combine(_folder.FullName, "renamed.exe");
        File.WriteAllText(path, "old");
        var installation = new CliInstallation(new NuGetVersion(1, 0, 0), null, path);
        var metadata = Metadata(Executable);
        var handler = new ReleaseHandler(metadata);
        using var http = new HttpClient(handler);
        var client = new GitHubReleaseClient(http, standalone: true);
        var options = Options.Parse(["update"]);

        var code = await UpdateCommand.RunAsync(options, TextWriter.Null, installation, client, CancellationToken.None);

        Assert.Equal(0, code);
        Assert.Equal("verified", File.ReadAllText(path));
        Assert.Single(_folder.GetFileSystemInfos());
        Assert.Equal($"https://github.com/East-Garden/EastGuard/releases/download/v1.10.0/{Executable}",
            handler.Requests.Last());
    }

    [Fact]
    public async Task RunAsync_CorruptDownload_PreservesExecutableAndRemovesStage()
    {
        var path = Path.Combine(_folder.FullName, "cli.exe");
        File.WriteAllText(path, "original");
        var installation = new CliInstallation(new NuGetVersion(1, 0, 0), null, path);
        var metadata = Metadata(Executable);
        using var http = new HttpClient(new ReleaseHandler(metadata, "corrupt"));
        var client = new GitHubReleaseClient(http, standalone: true);
        var options = Options.Parse(["update"]);

        await Assert.ThrowsAsync<InvalidDataException>(() =>
            UpdateCommand.RunAsync(options, TextWriter.Null, installation, client, CancellationToken.None));

        Assert.Equal("original", File.ReadAllText(path));
        Assert.Single(_folder.GetFileSystemInfos());
    }

    [Theory]
    [InlineData("rules", false, false, null, true)]
    [InlineData("rules --json", false, false, null, false)]
    [InlineData("rules --no-banner", false, false, null, false)]
    [InlineData("help --quiet", false, false, null, false)]
    [InlineData("help", true, false, null, false)]
    [InlineData("help", false, true, null, false)]
    [InlineData("help", false, false, "1", false)]
    [InlineData("help", false, false, "true", false)]
    [InlineData("update", false, false, null, false)]
    [InlineData("--version", false, false, null, false)]
    public void ShouldCheck_Invocation_RespectsAutomationAndUserPreferences(
        string arguments,
        bool redirected,
        bool ci,
        string? disabled,
        bool expected)
    {
        var options = Options.Parse(arguments.Split(' '));

        var shouldCheck = UpdateNotice.ShouldCheck(options, redirected, ci, disabled);
        Assert.Equal(expected, shouldCheck);
    }

    [Fact]
    public async Task CheckAsync_SecondRunWithinDay_ShowsCachedVersionUntilInstalled()
    {
        var installation = new CliInstallation(new NuGetVersion(1, 0, 0), _folder.FullName, null);
        var metadata = Metadata(Package);
        var handler = new ReleaseHandler(metadata);
        using var http = new HttpClient(handler);
        var client = new GitHubReleaseClient(http, standalone: false);
        var stamp = Path.Combine(_folder.FullName, "stamp");
        var updated = installation with { Version = new NuGetVersion(1, 10, 0) };

        var first = await UpdateNotice.CheckAsync(installation, client, stamp, CancellationToken.None);
        var second = await UpdateNotice.CheckAsync(installation, client, stamp, CancellationToken.None);
        var current = await UpdateNotice.CheckAsync(updated, client, stamp, CancellationToken.None);

        Assert.Single(handler.Requests);
        Assert.Equal("1.10.0", first);
        Assert.Equal(first, second);
        Assert.Null(current);
    }

    [Fact]
    public async Task CheckAsync_ExpiredCache_RefreshesAvailableVersion()
    {
        var installation = new CliInstallation(new NuGetVersion(1, 0, 0), _folder.FullName, null);
        var metadata = Metadata(Package);
        var handler = new ReleaseHandler(metadata);
        using var http = new HttpClient(handler);
        var client = new GitHubReleaseClient(http, standalone: false);
        var stamp = Path.Combine(_folder.FullName, "stamp");
        File.WriteAllText(stamp, "1.5.0");
        var expired = DateTime.UtcNow.AddDays(-2);
        File.SetLastWriteTimeUtc(stamp, expired);

        var available = await UpdateNotice.CheckAsync(installation, client, stamp, CancellationToken.None);

        Assert.Single(handler.Requests);
        Assert.Equal("1.10.0", available);
    }

    [Fact]
    public async Task CheckAsync_Offline_SilencesAutomaticChecksButExplicitCheckStillFails()
    {
        var installation = new CliInstallation(new NuGetVersion(1, 0, 0), _folder.FullName, null);
        var handler = new ReleaseHandler(null);
        using var http = new HttpClient(handler);
        var client = new GitHubReleaseClient(http, standalone: false);
        var stamp = Path.Combine(_folder.FullName, "stamp");
        var options = Options.Parse(["update", "--check"]);

        var first = await UpdateNotice.CheckAsync(installation, client, stamp, CancellationToken.None);
        var second = await UpdateNotice.CheckAsync(installation, client, stamp, CancellationToken.None);

        Assert.Single(handler.Requests);
        Assert.Null(first);
        Assert.Null(second);
        await Assert.ThrowsAsync<HttpRequestException>(() =>
            UpdateCommand.RunAsync(options, TextWriter.Null, installation, client, CancellationToken.None));
    }

    [Fact]
    public void FindToolDirectory_UnexpectedHostOrVersion_LeavesOtherToolsAlone()
    {
        var tools = _folder.FullName;
        var shim = Path.Combine(tools, OperatingSystem.IsWindows() ? "eastguard.exe" : "eastguard");
        var path = Path.Combine(tools, ".store", "eastguard.cli", "1.0.0", "eastguard.cli", "1.0.0",
            "tools", "net10.0", "any");
        var version = new NuGetVersion(1, 0, 0);

        var installed = CliInstallation.FindToolDirectory(path, shim, version);
        Assert.Equal(tools, installed);
        var wrongShim = CliInstallation.FindToolDirectory(path, "dotnet", version);
        Assert.Null(wrongShim);
        var wrongVersion = CliInstallation.FindToolDirectory(path, shim, new NuGetVersion(2, 0, 0));
        Assert.Null(wrongVersion);
        var wrongPath = CliInstallation.FindToolDirectory(tools, shim, version);
        Assert.Null(wrongPath);
    }

    [Fact]
    public async Task GetLatestAsync_NoSha256_RefusesRelease()
    {
        var metadata = Metadata(Package).Replace("sha256:", "sha512:");
        using var http = new HttpClient(new ReleaseHandler(metadata));
        var client = new GitHubReleaseClient(http, standalone: false);

        await Assert.ThrowsAsync<InvalidDataException>(() => client.GetLatestAsync(CancellationToken.None));
    }

    public void Dispose()
    {
        _folder.Delete(recursive: true);
    }

    private static string Metadata(string name, string tag = "v1.10.0", bool draft = false, bool prerelease = false)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes("verified"));
        var digest = Convert.ToHexString(hash);

        return $$"""
            {"tag_name":"{{tag}}","draft":{{JsonSerializer.Serialize(draft)}},
             "prerelease":{{JsonSerializer.Serialize(prerelease)}},
             "assets":[{"name":"{{name}}","digest":"sha256:{{digest}}","browser_download_url":"https://invalid/"}]}
            """;
    }

    private sealed class ReleaseHandler(string? metadata, string payload = "verified") : HttpMessageHandler
    {
        public List<string> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var url = request.RequestUri?.AbsoluteUri ?? "";
            Requests.Add(url);

            if (metadata == null)
            {
                throw new HttpRequestException();
            }

            var body = url == "https://api.github.com/repos/East-Garden/EastGuard/releases/latest" ? metadata : payload;
            var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) };

            return Task.FromResult(response);
        }
    }
}
