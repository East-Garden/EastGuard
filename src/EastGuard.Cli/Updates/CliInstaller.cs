using System.Diagnostics;

namespace EastGuard.Cli.Updates;

internal static class CliInstaller
{
    public static async Task<string?> InstallAsync(
        CliInstallation installation,
        CliRelease release,
        IReleaseClient client,
        CancellationToken cancellationToken)
    {
        var stage = installation.Executable == null
            ? Directory.CreateTempSubdirectory("EastGuard-")
            : Directory.CreateDirectory($"{installation.Executable}.{Guid.NewGuid():N}.tmp");

        string? pendingLog = null;

        try
        {
            var download = Path.Combine(stage.FullName, release.FileName);
            await client.DownloadAsync(release, download, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            if (installation.Executable != null)
            {
                ReplaceExecutable(installation.Executable, download);
            }
            else if (installation.ToolDirectory != null && OperatingSystem.IsWindows())
            {
                pendingLog = WindowsToolUpdate.Schedule(installation.ToolDirectory, release, stage.FullName);
            }
            else if (installation.ToolDirectory != null)
            {
                await UpdateToolAsync(installation.ToolDirectory, release, stage.FullName);
            }

            return pendingLog;
        }
        finally
        {
            if (pendingLog == null)
            {
                stage.Delete(recursive: true);
            }
        }
    }

    private static void ReplaceExecutable(string executable, string download)
    {
        // Windows allows a running image to be renamed but can prevent overwriting it.
        var backup = $"{executable}.{Guid.NewGuid():N}.old";
        File.Move(executable, backup);

        try
        {
            File.Move(download, executable);
        }
        catch
        {
            File.Move(backup, executable);

            throw;
        }

        try
        {
            File.Delete(backup);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // A running Windows process may keep the previous image locked until it exits.
        }
    }

    private static async Task UpdateToolAsync(string tools, CliRelease release, string stage)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = stage,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            ArgumentList =
            {
                "tool", "update", "EastGuard.Cli", "--tool-path", tools,
                "--version", release.Version.ToNormalizedString(), "--source", stage
            }
        };
        start.Environment["NUGET_PACKAGES"] = Path.Combine(stage, "cache");
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start dotnet.");

        // Let the SDK finish once it has begun replacing the installed tool.
        var output = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
        var error = process.StandardError.ReadToEndAsync(CancellationToken.None);
        await process.WaitForExitAsync(CancellationToken.None);
        await Task.WhenAll(output, error);

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"dotnet tool update failed. {await error} {await output}");
        }
    }
}
