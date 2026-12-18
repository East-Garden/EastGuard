using EastGuard.Cli.Banner;
using NuGet.Versioning;

namespace EastGuard.Cli.Updates;

internal static class UpdateNotice
{
    public static async Task<string?> FindAvailableAsync(
        CliInstallation installation,
        Options options,
        CancellationToken cancellationToken)
    {
        try
        {
            var redirected = Console.IsOutputRedirected || Console.IsErrorRedirected || Console.IsInputRedirected;
            var disabled = Environment.GetEnvironmentVariable("EASTGUARD_NO_UPDATE_CHECK");

            if (!ShouldCheck(options, redirected, ConsoleBanner.IsContinuousIntegration, disabled))
            {
                return null;
            }

            var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

            if (!installation.CanUpdate || string.IsNullOrEmpty(root))
            {
                return null;
            }

            using var http = GitHubReleaseClient.CreateHttpClient();
            http.Timeout = TimeSpan.FromSeconds(2);
            var client = new GitHubReleaseClient(http, standalone: installation.Executable != null);
            var stamp = Path.Combine(root, "EastGuard", "last-update-check");

            return await CheckAsync(installation, client, stamp, cancellationToken);
        }
        catch (Exception)
        {
            // Optional notices must never affect command output or exit status, even when offline.
            return null;
        }
    }

    internal static bool ShouldCheck(Options options, bool redirected, bool continuousIntegration, string? disabled)
    {
        return options.Command is not ("update" or "version")
            && TerminalCapabilities.ShouldShow(options, redirected, continuousIntegration) && disabled != "1"
            && !string.Equals(disabled, "true", StringComparison.OrdinalIgnoreCase);
    }

    internal static async Task<string?> CheckAsync(
        CliInstallation installation,
        IReleaseClient client,
        string stamp,
        CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(stamp) ?? throw new ArgumentException(nameof(stamp));
        Directory.CreateDirectory(directory);
        var now = DateTime.UtcNow;
        var lastCheck = File.GetLastWriteTimeUtc(stamp);

        if (lastCheck <= now && now - lastCheck < TimeSpan.FromDays(1))
        {
            var cached = await File.ReadAllTextAsync(stamp, cancellationToken);

            if (NuGetVersion.TryParse(cached, out var version) && !version.IsPrerelease
                && VersionComparer.VersionRelease.Compare(version, installation.Version) > 0)
            {
                return version.ToNormalizedString();
            }

            return null;
        }

        // Record attempts as well as successes to avoid repeated timeouts while offline.
        await File.WriteAllTextAsync(stamp, "", cancellationToken);
        CliRelease latest;

        try
        {
            latest = await client.GetLatestAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException)
        {
            return null;
        }

        var number = latest.Version.ToNormalizedString();
        await File.WriteAllTextAsync(stamp, number, cancellationToken);

        return latest.IsNewerThan(installation.Version) ? number : null;
    }
}
