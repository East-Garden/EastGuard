using EastGuard.Cli.Banner;

namespace EastGuard.Tests;

public sealed class WindowsTerminalViewportTests
{
    [Theory]
    [InlineData(120, 40, 8, 21)]
    [InlineData(120, 40, 12, 24)]
    [InlineData(79, 24, 9.5, 23.5)]
    public void FromVisibleRows_FocusedPaneWithUniformRows_MeasuresTheFontCell(
        int columns, int rows, double cellWidth, double cellHeight)
    {
        var bounds = CreateBounds(columns, rows, cellWidth, cellHeight);

        var size = WindowsTerminalViewport.FromVisibleRows(columns, rows, bounds);

        Assert.Equal(new CellSize(cellWidth, cellHeight), size);
    }

    [Fact]
    public void FromVisibleRows_RoundedScreenCoordinates_UsesTheFullViewportHeight()
    {
        double[] bounds =
        [
            12, 8, 384, 22,
            12, 30, 384, 21,
            12, 51, 384, 22,
            12, 73, 384, 21
        ];

        var size = WindowsTerminalViewport.FromVisibleRows(40, 4, bounds);

        Assert.Equal(new CellSize(9.6, 21.5), size);
    }

    [Fact]
    public void FromVisibleRows_IncompleteOrInconsistentViewport_ReturnsNoSize()
    {
        var bounds = CreateBounds(120, 40, 8, 21);
        var clipped = (double[])bounds.Clone();
        clipped[6] -= 8;
        var misaligned = (double[])bounds.Clone();
        misaligned[4] += 8;

        var tooFewRows = WindowsTerminalViewport.FromVisibleRows(120, 39, bounds);
        Assert.Null(tooFewRows);
        var clippedSize = WindowsTerminalViewport.FromVisibleRows(120, 40, clipped);
        Assert.Null(clippedSize);
        var misalignedSize = WindowsTerminalViewport.FromVisibleRows(120, 40, misaligned);
        Assert.Null(misalignedSize);
        var noColumns = WindowsTerminalViewport.FromVisibleRows(0, 40, bounds);
        Assert.Null(noColumns);
    }

    private static double[] CreateBounds(int columns, int rows, double cellWidth, double cellHeight)
    {
        var bounds = new double[rows * 4];

        for (var row = 0; row < rows; row++)
        {
            bounds[row * 4] = -100;
            bounds[row * 4 + 1] = 50 + row * cellHeight;
            bounds[row * 4 + 2] = columns * cellWidth;
            bounds[row * 4 + 3] = cellHeight;
        }

        return bounds;
    }
}
