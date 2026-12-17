using System.Reflection;
using NuGet.Versioning;

namespace EastGuard.Cli.Updates;

internal sealed record CliInstallation(NuGetVersion Version, string? ToolDirectory, string? Executable)
{
    public bool CanUpdate => ToolDirectory != null || Executable != null;

    public static CliInstallation Detect()
    {
        var assembly = typeof(Program).Assembly;
        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? throw new InvalidOperationException("The CLI build has no version.");
        var current = NuGetVersion.Parse(version);
        var standalone = assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Any(a => a.Key == "EastGuardDistribution" && a.Value == "win-x64");

        var executable = Environment.ProcessPath;

        if (standalone && OperatingSystem.IsWindows() && assembly == Assembly.GetEntryAssembly()
            && executable != null && !Path.GetFileName(executable).Equals("dotnet.exe", StringComparison.OrdinalIgnoreCase))
        {
            return new CliInstallation(current, null, executable);
        }

        var tools = FindToolDirectory(AppContext.BaseDirectory, executable, current);

        return new CliInstallation(current, tools, null);
    }

    internal static string? FindToolDirectory(string baseDirectory, string? processPath, NuGetVersion version)
    {
        // SDK shims load .store/eastguard.cli/V/eastguard.cli/V/tools/TFM/any.
        // Never infer an update target from the working directory or a local tool manifest.
        var directory = new DirectoryInfo(baseDirectory).Parent?.Parent;
        var number = version.ToNormalizedString();
        string[] segments = ["tools", number, "eastguard.cli", number, "eastguard.cli", ".store"];

        foreach (var segment in segments)
        {
            if (directory == null || !directory.Name.Equals(segment, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            directory = directory.Parent;
        }

        if (directory == null)
        {
            return null;
        }

        var shim = OperatingSystem.IsWindows() ? "eastguard.exe" : "eastguard";
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        return string.Equals(processPath, Path.Combine(directory.FullName, shim), comparison)
            ? directory.FullName
            : null;
    }
}
