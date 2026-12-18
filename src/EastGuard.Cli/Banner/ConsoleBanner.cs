using System.Text;
using EastGuard.Cli.Updates;

namespace EastGuard.Cli.Banner;

internal static class ConsoleBanner
{
    private static readonly string[] CiVariables =
    [
        "CI", "CONTINUOUS_INTEGRATION", "GITHUB_ACTIONS", "TF_BUILD", "GITLAB_CI", "JENKINS_URL",
        "TEAMCITY_VERSION", "BUILDKITE", "CIRCLECI", "TRAVIS", "APPVEYOR", "BITBUCKET_BUILD_NUMBER"
    ];

    public static bool IsContinuousIntegration => CiVariables.Any(IsCiVariableSet);

    public static async Task TryWriteAsync(Options options, CancellationToken cancellationToken)
    {
        try
        {
            if (!TerminalCapabilities.ShouldShow(options, Console.IsOutputRedirected, IsContinuousIntegration))
            {
                return;
            }

            var windows = OperatingSystem.IsWindows() ? WindowsTerminal.Open() : null;
            var term = Environment.GetEnvironmentVariable("TERM");
            var dumb = string.Equals(term, "dumb", StringComparison.OrdinalIgnoreCase);
            var windowsSession = Environment.GetEnvironmentVariable("WT_SESSION");
            var windowsTerminalSession = windows != null && !string.IsNullOrEmpty(windowsSession);
            var color = TerminalCapabilities.GetColorMode(
                options.Banner.NoColor ? "1" : Environment.GetEnvironmentVariable("NO_COLOR"),
                term, Environment.GetEnvironmentVariable("COLORTERM"), windowsSession, windows != null);
            var unicode = !dumb && (windows != null || Console.OutputEncoding.CodePage == Encoding.UTF8.CodePage);
            var terminal = new TerminalCapabilities(Console.WindowWidth, Console.WindowHeight, unicode, color);
            var configuredRatio = options.Banner.GetConfiguredAspectRatio(
                Environment.GetEnvironmentVariable(BannerOptions.AspectRatioVariable));
            var estimate = windowsTerminalSession ? CellSize.WindowsTerminalEstimate : CellSize.Fallback;
            var ratio = configuredRatio ?? estimate.AspectRatio;

            // Both the shield and the bitmap lettering depend on the cell size.
            if (configuredRatio == null && !Console.IsInputRedirected && !dumb && unicode
                && options.Banner.Mode != BannerMode.Minimal
                && terminal.Columns > WordmarkRenderer.MinimumCompactWidth
                && terminal.Rows > WordmarkRenderer.CompactUnicodeHeight + 2)
            {
                var cellSize = windows != null
                    ? await windows.GetCellSizeAsync(
                        windowsTerminalSession, terminal.Columns, terminal.Rows, cancellationToken)
                    : UnixTerminal.GetCellSize();
                terminal = terminal with { Columns = Console.WindowWidth, Rows = Console.WindowHeight };

                if (cellSize is { } size && BannerOptions.IsSupportedAspectRatio(size.AspectRatio))
                {
                    ratio = size.AspectRatio;
                }
            }

            cancellationToken.ThrowIfCancellationRequested();
            var layout = BannerLayout.Select(options.Banner.Mode, terminal, ratio);

            if (layout.Mode == BannerMode.Disabled)
            {
                return;
            }

            var installation = CliInstallation.Detect();
            var current = installation.Version.ToNormalizedString();
            var available = await UpdateNotice.FindAvailableAsync(installation, options, cancellationToken);
            layout = layout.WithVersion(terminal, current, available);

            if (windows != null)
            {
                windows.WriteBanner(layout, ratio, terminal.Color);
            }
            else
            {
                var bannerText = BannerRenderer.Render(layout, ratio, terminal.Color);
                Console.WriteLine(bannerText);
            }
        }
        catch (Exception)
        {
            // Optional startup decoration must never change command execution or its exit code.
        }
    }

    private static bool IsCiVariableSet(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);

        return !string.IsNullOrWhiteSpace(value) && value != "0"
            && !string.Equals(value, "false", StringComparison.OrdinalIgnoreCase);
    }
}
