using System.ComponentModel;
using System.Diagnostics;
using EastGuard.Cli.Banner;

namespace EastGuard.Cli;

internal static class ReportBrowser
{
    public static void TryOpen(Options options)
    {
        var redirected = Console.IsInputRedirected || Console.IsOutputRedirected || Console.IsErrorRedirected;
        var interactive = !redirected && !ConsoleBanner.IsContinuousIntegration
            && Environment.GetEnvironmentVariable("TERM") != "dumb";

        try
        {
            var start = CreateStartInfo(options, interactive);

            if (start == null)
            {
                return;
            }

            using var browser = Process.Start(start);
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException
            or NotSupportedException or UriFormatException or IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Could not open the browser. Open {options.ReportPath} manually.");
        }
    }

    internal static ProcessStartInfo? CreateStartInfo(Options options, bool interactive)
    {
        if (!interactive || options.Command != "analyze" || options.ReportPath == null
            || options.NoOpen || options.Json || options.Quiet)
        {
            return null;
        }

        var path = Path.GetFullPath(options.ReportPath);
        var report = new Uri(path);

        return new ProcessStartInfo(report.AbsoluteUri) { UseShellExecute = true };
    }
}
