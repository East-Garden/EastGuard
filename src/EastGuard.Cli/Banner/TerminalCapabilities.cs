namespace EastGuard.Cli.Banner;

internal sealed record TerminalCapabilities(int Columns, int Rows, bool Unicode, ColorMode Color)
{
    public static bool ShouldShow(Options options, bool outputRedirected, bool continuousIntegration)
    {
        return !outputRedirected && !continuousIntegration && !options.Json && !options.Quiet
            && options.Banner.Mode != BannerMode.Disabled;
    }

    public static ColorMode GetColorMode(
        string? noColor, string? term, string? colorTerm, string? windowsTerminal, bool windowsConsole)
    {
        if (noColor != null || string.Equals(term, "dumb", StringComparison.OrdinalIgnoreCase))
        {
            return ColorMode.Monochrome;
        }

        if (!string.IsNullOrEmpty(windowsTerminal)
            || string.Equals(colorTerm, "truecolor", StringComparison.OrdinalIgnoreCase)
            || string.Equals(colorTerm, "24bit", StringComparison.OrdinalIgnoreCase)
            || term?.EndsWith("-direct", StringComparison.OrdinalIgnoreCase) == true)
        {
            return ColorMode.TrueColor;
        }

        if (term?.Contains("256color", StringComparison.OrdinalIgnoreCase) == true)
        {
            return ColorMode.Indexed256;
        }

        return windowsConsole || !string.IsNullOrWhiteSpace(term) || !string.IsNullOrWhiteSpace(colorTerm)
            ? ColorMode.Basic16
            : ColorMode.Monochrome;
    }
}
