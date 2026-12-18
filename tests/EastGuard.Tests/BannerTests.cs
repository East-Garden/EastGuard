using System.Text.RegularExpressions;
using EastGuard.Cli;
using EastGuard.Cli.Banner;

namespace EastGuard.Tests;

public sealed class BannerTests
{
    public static IEnumerable<object[]> TerminalSizes()
    {
        int[] columns = [40, 60, 80, 100, 120, 160, 200];
        (int Width, int Height)[] cells = [(8, 16), (9, 16), (9, 20), (10, 20), (8, 20), (8, 21), (8, 24), (12, 24)];

        foreach (var (width, height) in cells)
        {
            foreach (var column in columns)
            {
                yield return [width, height, column];
            }
        }
    }

    [Theory]
    [MemberData(nameof(TerminalSizes))]
    public void Render_TerminalSizeMatrix_FitsAndRetainsText(int width, int height, int columns)
    {
        var cell = new CellSize(width, height);
        var terminal = new TerminalCapabilities(columns, 25, true, ColorMode.TrueColor);
        var layout = BannerLayout.Select(BannerMode.Auto, terminal, cell.AspectRatio);
        layout = layout.WithVersion(terminal, "1.0.0", "1.10.0");
        var rendered = BannerRenderer.Render(layout, cell.AspectRatio, terminal.Color);
        var plain = Regex.Replace(rendered, @"\x1b\[[0-9;]*m", "");
        var rows = plain.Split(Environment.NewLine);

        Assert.Equal((double)height / width, cell.AspectRatio);
        Assert.All(rows, row => Assert.True(row.Length < columns, $"Line uses {row.Length} of {columns} columns."));
        Assert.Contains(WordmarkRenderer.Description, plain, StringComparison.Ordinal);
        Assert.Contains("v1.0.0", plain);
        Assert.Contains("v1.10.0 available", plain);
        Assert.Equal(layout.Mode == BannerMode.Full, plain.Contains(WordmarkRenderer.Attribution, StringComparison.Ordinal));
        Assert.EndsWith("\u001b[39m", rendered, StringComparison.Ordinal);
        Assert.DoesNotContain("\u001b[48;", rendered, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(120, "1.10.0", "EastGuard v1.0.0  |  v1.10.0 available  |  eastguard update")]
    [InlineData(35, "1.10.0", "EastGuard v1.0.0 -> v1.10.0")]
    [InlineData(35, null, "EastGuard v1.0.0")]
    [InlineData(10, null, "EastGuard\nv1.0.0")]
    public void Render_Minimal_FitsVersionAndUpdateInAvailableSpace(int columns, string? available, string expected)
    {
        var terminal = new TerminalCapabilities(columns, 25, Unicode: true, ColorMode.Monochrome);
        var layout = BannerLayout.Select(BannerMode.Minimal, terminal, 2);
        layout = layout.WithVersion(terminal, "1.0.0", available);

        var rendered = BannerRenderer.Render(layout, 2, terminal.Color);

        var normalized = rendered.ReplaceLineEndings("\n");
        Assert.Equal(expected, normalized);
    }

    [Theory]
    [InlineData(0, 25, true, "Disabled")]
    [InlineData(9, 25, true, "Disabled")]
    [InlineData(10, 25, true, "Minimal")]
    [InlineData(35, 25, true, "Minimal")]
    [InlineData(40, 25, true, "Compact")]
    [InlineData(60, 25, true, "Compact")]
    [InlineData(80, 25, true, "Compact")]
    [InlineData(100, 25, true, "Full")]
    [InlineData(200, 8, true, "Compact")]
    [InlineData(200, 5, true, "Minimal")]
    [InlineData(200, 1, true, "Disabled")]
    [InlineData(200, 25, false, "Compact")]
    public void Select_AvailableSpace_ChoosesLargestUsableLayout(int columns, int rows, bool unicode, string expected)
    {
        var terminal = new TerminalCapabilities(columns, rows, unicode, ColorMode.Monochrome);
        var layout = BannerLayout.Select(BannerMode.Auto, terminal, CellSize.Fallback.AspectRatio);
        var rendered = BannerRenderer.Render(layout, CellSize.Fallback.AspectRatio, terminal.Color);

        Assert.Equal(expected, layout.Mode.ToString());

        if (!unicode)
        {
            Assert.All(rendered, character => Assert.True(char.IsAscii(character)));
        }

        if (layout.Mode == BannerMode.Disabled)
        {
            Assert.Empty(rendered);
        }
    }

    [Theory]
    [InlineData(80, "full", "Compact")]
    [InlineData(120, "compact", "Compact")]
    [InlineData(120, "minimal", "Minimal")]
    public void Select_ExplicitMode_FitsWithoutUpgrading(int columns, string option, string expected)
    {
        var options = Options.Parse(["rules", "--banner-mode", option, "--banner-aspect-ratio", "2.2"]);
        var terminal = new TerminalCapabilities(columns, 25, true, ColorMode.Monochrome);
        var layout = BannerLayout.Select(options.Banner.Mode, terminal, options.Banner.AspectRatio ?? 0);

        Assert.Equal(expected, layout.Mode.ToString());
        Assert.Equal(2.2, options.Banner.AspectRatio);
    }

    [Fact]
    public void Render_TallCells_WidensShieldAndLettersTogether()
    {
        var terminal = new TerminalCapabilities(120, 25, true, ColorMode.Monochrome);
        var regular = BannerLayout.Select(BannerMode.Auto, terminal, 2);
        var tall = BannerLayout.Select(BannerMode.Auto, terminal, 21.0 / 8);

        Assert.Equal(BannerMode.Full, tall.Mode);
        Assert.Equal(33, tall.ShieldWidth);
        Assert.InRange(tall.ShieldWidth * 8.0 / (tall.ShieldHeight * 21), 0.78, 0.81);
        Assert.NotNull(regular.Wordmark);
        Assert.NotNull(tall.Wordmark);
        Assert.True(tall.Wordmark.GuardStart > regular.Wordmark.GuardStart);
        Assert.StartsWith("███████ ", tall.Wordmark.Rows[0], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null, "2.625", 2.625)]
    [InlineData("2.2", "2.625", 2.2)]
    [InlineData(null, "NaN", null)]
    [InlineData(null, "2,625", null)]
    public void GetConfiguredAspectRatio_ProfileSetting_PrefersTheCommandLineAndIgnoresInvalidSettings(
        string? flagValue, string? setting, double? expected)
    {
        string[] flags = flagValue == null ? ["rules"] : ["rules", "--banner-aspect-ratio", flagValue];
        var banner = Options.Parse(flags).Banner;

        var actual = banner.GetConfiguredAspectRatio(setting);
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("--banner-mode", "wide")]
    [InlineData("--banner-mode", "1")]
    [InlineData("--banner-aspect-ratio", "0")]
    [InlineData("--banner-aspect-ratio", "NaN")]
    [InlineData("--banner-aspect-ratio", "Infinity")]
    [InlineData("--banner-aspect-ratio", "9")]
    [InlineData("--banner-aspect-ratio", "2,2")]
    public void Parse_InvalidBannerOption_ReportsUsageError(string flag, string value)
    {
        var error = Assert.Throws<ArgumentException>(() => Options.Parse(["rules", flag, value]));

        Assert.Contains(flag, error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null, false, false, true)]
    [InlineData(null, true, false, false)]
    [InlineData(null, false, true, false)]
    [InlineData("--no-banner", false, false, false)]
    [InlineData("--quiet", false, false, false)]
    [InlineData("--json", false, false, false)]
    [InlineData("--no-color", false, false, true)]
    public void ShouldShow_ExecutionContext_ProtectsCommandOutput(
        string? flag, bool redirected, bool ci, bool expected)
    {
        var options = Options.Parse(flag == null ? ["rules"] : ["rules", flag]);

        var visible = TerminalCapabilities.ShouldShow(options, redirected, ci);
        Assert.Equal(expected, visible);
    }

    [Theory]
    [InlineData("TrueColor", "\u001b[38;2;244;247;250m")]
    [InlineData("Indexed256", "\u001b[38;5;")]
    [InlineData("Basic16", "\u001b[97m")]
    [InlineData("Monochrome", "")]
    public void Render_Minimal_UsesTheSelectedForegroundEncoding(string mode, string expectedPrefix)
    {
        var layout = new BannerLayout(BannerMode.Minimal);
        var banner = BannerRenderer.Render(layout, 2.2, Enum.Parse<ColorMode>(mode));

        Assert.StartsWith(expectedPrefix, banner, StringComparison.Ordinal);
        Assert.Equal("EastGuard", Regex.Replace(banner, @"\x1b\[[0-9;]*m", ""));
        Assert.Equal(mode != "Monochrome", banner.Contains('\u001b'));
    }

    [Theory]
    [InlineData(0, 40, 125, 252)]
    [InlineData(1, 32, 156, 243)]
    [InlineData(2, 25, 188, 234)]
    [InlineData(3, 35, 197, 206)]
    [InlineData(4, 45, 206, 177)]
    public void At_GradientPosition_InterpolatesThroughAllThreeStops(int column, int red, int green, int blue)
    {
        var color = ColorGradient.At(column, 5);

        Assert.Equal(new Rgb(red, green, blue), color);
    }
}
