using System.Diagnostics;

namespace EastGuard.Cli.Updates;

internal static class WindowsToolUpdate
{
    // The SDK cannot uninstall the running tool's locked directory. Wait outside the tool store.
    // Keep paths and version data out of PowerShell syntax.
    private const string Update = """
        $ErrorActionPreference = 'Stop'
        $stage = $env:EASTGUARD_STAGE
        $log = Join-Path $stage 'update.log'
        try {
            $parent = Get-Process -Id $env:EASTGUARD_PARENT -ErrorAction SilentlyContinue
            if ($parent) { $parent.WaitForExit() }
            $package = Join-Path $stage "EastGuard.Cli.$env:EASTGUARD_TARGET.nupkg"
            $sha = [Security.Cryptography.SHA256]::Create()
            $hash = [BitConverter]::ToString($sha.ComputeHash([IO.File]::ReadAllBytes($package)))
            if ($hash.Replace('-', '') -ne $env:EASTGUARD_DIGEST) {
                throw 'The verified package changed before installation.'
            }
            $version = $env:EASTGUARD_TARGET
            $tools = $env:EASTGUARD_TOOLS
            & dotnet tool update EastGuard.Cli --tool-path $tools --version $version --source $stage *> $log
            if ($LASTEXITCODE) { exit $LASTEXITCODE }
            Remove-Item -LiteralPath $package
        } catch {
            $_ | Out-File -LiteralPath $log -Append
            exit 2
        }
        """;

    public static string Schedule(string tools, CliRelease release, string stage)
    {
        var system = Environment.GetFolderPath(Environment.SpecialFolder.System);
        var shell = Path.Combine(system, "WindowsPowerShell", "v1.0", "powershell.exe");
        var start = new ProcessStartInfo(shell)
        {
            WorkingDirectory = stage,
            UseShellExecute = false,
            CreateNoWindow = true,
            ArgumentList = { "-NoProfile", "-NonInteractive", "-Command", Update }
        };
        start.Environment["EASTGUARD_PARENT"] = Environment.ProcessId.ToString();
        start.Environment["EASTGUARD_STAGE"] = stage;
        start.Environment["EASTGUARD_TOOLS"] = tools;
        start.Environment["EASTGUARD_TARGET"] = release.Version.ToNormalizedString();
        start.Environment["EASTGUARD_DIGEST"] = release.Digest;
        start.Environment["NUGET_PACKAGES"] = Path.Combine(stage, "cache");
        using var helper = Process.Start(start) ?? throw new InvalidOperationException("Could not start PowerShell.");

        return Path.Combine(stage, "update.log");
    }
}
