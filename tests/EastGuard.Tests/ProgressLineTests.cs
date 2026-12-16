using EastGuard.Cli;

namespace EastGuard.Tests;

public sealed class ProgressLineTests
{
    [Fact]
    public void Draw_ShorterMessage_AdvancesSpinnerAndErasesPreviousText()
    {
        using var output = new StringWriter();
        var line = new ProgressLine(output);

        line.Draw("Loading", columns: 40);
        line.Draw("Saving", columns: 40);
        line.Clear(columns: 40);

        Assert.Equal("\r| Loading\r/ Saving \r        \r", output.ToString());
    }

    [Fact]
    public void Draw_NarrowTerminal_LeavesLastColumnFreeEvenAfterResize()
    {
        using var output = new StringWriter();
        var line = new ProgressLine(output);

        line.Draw("Loading", columns: 7);
        line.Draw("Saving", columns: 4);
        line.Clear(columns: 4);

        Assert.Equal("\r| Load\r/ S\r   \r", output.ToString());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Draw_NoSpaceForSpinner_WritesNothing(int columns)
    {
        using var output = new StringWriter();
        var line = new ProgressLine(output);

        line.Draw("Loading", columns);
        line.Clear(columns);

        Assert.Empty(output.ToString());
    }

    [Fact]
    public void Clear_NoFrameDrawn_WritesNothing()
    {
        using var output = new StringWriter();
        var line = new ProgressLine(output);

        line.Clear(columns: 80);

        Assert.Empty(output.ToString());
    }
}
