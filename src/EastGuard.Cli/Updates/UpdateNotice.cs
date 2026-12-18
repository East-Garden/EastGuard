using System.Globalization;
using EastGuard.Cli.Banner;

namespace EastGuard.Cli.Updates;

internal static class UpdateNotice
{
    public static async Task TryWriteAsync(Options options, CancellationToken cancellationToken)
    {
        try
        {
            var redirected = Console.IsOutputRedirected || Console.IsErrorRedirected || Console.IsInputRedirected;
            var disabled = Environment.GetEnvironmentVariable("EASTGUARD_NO_UPDATE_CHECK");

            if (!ShouldCheck(options, redirected, ConsoleBanner.IsContinuousIntegration, disabled))
            {
                return;
            }

            var installation = CliInstallation.Detect();
            var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

            if (!installation.CanUpdate || string.IsNullOrEmpty(root))
            {
                return;
            }

            using var http = GitHubReleaseClient.CreateHttpClient();
            http.Timeout = TimeSpan.FromSeconds(2);
            var client = new GitHubReleaseClient(http, standalone: installation.Executable != null);
            var stamp = Path.Combine(root, "EastGuard", "last-update-check");

            await CheckAsync(installation, client, stamp, Console.Error, cancellationToken);
        }
        catch (Exception)
        {
            // Optional notices must never affect command output or exit status, even when offline.
        }
    }

    internal static bool ShouldCheck(Options options, bool redirected, bool continuousIntegration, string? disabled)
    {
        return options.Command is not ("update" or "version") && !options.Quiet && !options.Json
            && !redirected && !continuousIntegration && disabled != "1"
            && !string.Equals(disabled, "true", StringComparison.OrdinalIgnoreCase);
    }

    internal static async Task CheckAsync(
        CliInstallation installation,
        IReleaseClient client,
        string stamp,
        TextWriter error,
        CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(stamp) ?? throw new ArgumentException(nameof(stamp)));
        var now = DateTime.UtcNow;
        var lastCheck = File.GetLastWriteTimeUtc(stamp);

        if (lastCheck <= now && now - lastCheck < TimeSpan.FromDays(1))
        {
            return;
        }

        // Record attempts as well as successes to avoid repeated timeouts while offline.
        await File.WriteAllTextAsync(stamp, now.ToString("O", CultureInfo.InvariantCulture), cancellationToken);
        CliRelease latest;

        try
        {
            latest = await client.GetLatestAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException)
        {
            return;
        }

        if (latest.IsNewerThan(installation.Version))
        {
            error.WriteLine($"EastGuard {latest.Version} is available. Run 'eastguard update' to install it.");
        }
    }
}
