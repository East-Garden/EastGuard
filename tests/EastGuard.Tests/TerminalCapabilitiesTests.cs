using EastGuard.Cli.Banner;

namespace EastGuard.Tests;

public sealed class TerminalCapabilitiesTests
{
    [Theory]
    [InlineData(null, null, null, null, true, "Basic16")]
    [InlineData(null, null, "truecolor", null, false, "TrueColor")]
    [InlineData(null, null, "24bit", null, false, "TrueColor")]
    [InlineData(null, "xterm-direct", null, null, false, "TrueColor")]
    [InlineData(null, null, null, "terminal-session", false, "TrueColor")]
    [InlineData(null, null, null, null, false, "Monochrome")]
    [InlineData(null, "xterm-256color", null, null, false, "Indexed256")]
    [InlineData(null, "xterm", null, null, false, "Basic16")]
    [InlineData(null, null, "", "", false, "Monochrome")]
    [InlineData("1", null, "truecolor", "terminal-session", true, "Monochrome")]
    [InlineData("", null, "truecolor", null, true, "Monochrome")]
    [InlineData(null, "dumb", "truecolor", "terminal-session", true, "Monochrome")]
    [InlineData(null, "DUMB", "truecolor", null, true, "Monochrome")]
    public void GetColorMode_UsesCapabilitiesAndRespectsOptOuts(
        string? noColor, string? term, string? colorTerm, string? windowsTerminal, bool windowsConsole, string expected)
    {
        var color = TerminalCapabilities.GetColorMode(noColor, term, colorTerm, windowsTerminal, windowsConsole);

        Assert.Equal(expected, color.ToString());
    }
}
