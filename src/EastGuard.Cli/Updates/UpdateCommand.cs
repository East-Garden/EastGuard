using System.Text.Json;

namespace EastGuard.Cli.Updates;

internal static class UpdateCommand
{
    public static async Task<int> ExecuteAsync(Options options, TextWriter output, CancellationToken cancellationToken)
    {
        var installation = CliInstallation.Detect();

        if (options.Command == "version")
        {
            var version = installation.Version.ToNormalizedString();
            var info = new VersionInfo(version, installation.CanUpdate);
            output.WriteLine(options.Json ? JsonSerializer.Serialize(info, JsonSerializerOptions.Web) : version);

            return 0;
        }

        using var http = GitHubReleaseClient.CreateHttpClient();
        var client = new GitHubReleaseClient(http, standalone: installation.Executable != null);

        return await RunAsync(options, output, installation, client, cancellationToken);
    }

    internal static async Task<int> RunAsync(
        Options options,
        TextWriter output,
        CliInstallation installation,
        IReleaseClient client,
        CancellationToken cancellationToken)
    {
        var release = await client.GetLatestAsync(cancellationToken);
        var current = installation.Version.ToNormalizedString();
        var latest = release.Version.ToNormalizedString();
        var available = release.IsNewerThan(installation.Version);
        var installed = false;
        string? pendingLog = null;

        if (available && !options.CheckOnly)
        {
            if (!installation.CanUpdate)
            {
                throw new InvalidOperationException(
                    "Run update from the installed EastGuard tool or Windows executable. " +
                    "For source builds and tool manifests, update the checkout or manifest separately.");
            }

            pendingLog = await CliInstaller.InstallAsync(installation, release, client, cancellationToken);
            installed = pendingLog == null;
        }

        if (options.Json)
        {
            var result = new UpdateResult(current, latest, available, installed, installation.CanUpdate, pendingLog);
            output.WriteLine(JsonSerializer.Serialize(result, JsonSerializerOptions.Web));
        }
        else if (pendingLog != null)
        {
            output.WriteLine($"EastGuard {latest} will install after this command exits.");
            output.WriteLine($"Check 'eastguard version' in a few seconds. Update log: {pendingLog}");
        }
        else if (installed)
        {
            output.WriteLine($"Updated EastGuard from {current} to {latest}.");
        }
        else if (available)
        {
            var action = installation.CanUpdate ? "Run 'eastguard update'." : "Update this installation manually.";
            output.WriteLine($"EastGuard {latest} is available (running {current}). {action}");
        }
        else
        {
            output.WriteLine($"EastGuard {current} is up to date. Latest stable version is {latest}.");
        }

        return 0;
    }

    private sealed record VersionInfo(string Version, bool CanUpdate);

    private sealed record UpdateResult(
        string CurrentVersion,
        string LatestVersion,
        bool UpdateAvailable,
        bool Updated,
        bool CanUpdate,
        string? PendingLog);
}
