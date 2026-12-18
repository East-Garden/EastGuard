using EastGuard.Cli.Banner;

namespace EastGuard.Tests;

public sealed class CellSizeTests
{
    [Theory]
    [InlineData("\u001b[6;16;8t", 8, 16)]
    [InlineData("\u001b[6;20;9t", 9, 20)]
    [InlineData("\u001b[6;24;12t", 12, 24)]
    public void ParseResponse_ValidReport_ReadsHeightBeforeWidth(string reply, int width, int height)
    {
        var size = CellSize.ParseResponse(reply);

        Assert.Equal(new CellSize(width, height), size);
    }

    [Theory]
    [InlineData("")]
    [InlineData("\u001b[6;")]
    [InlineData("\u001b[6;20;9")]
    [InlineData("\u001b[6;20t")]
    [InlineData("\u001b[4;20;9t")]
    [InlineData("\u001b[6;0;9t")]
    [InlineData("\u001b[6;20;0t")]
    [InlineData("\u001b[6;20;-9t")]
    [InlineData("\u001b[6;20;9;1t")]
    [InlineData("\u001b[6;20;999999t")]
    [InlineData("q\u001b[6;20;9t")]
    [InlineData("\u001b[6;20;9tq")]
    public void ParseResponse_UnrelatedInvalidOrIncompleteReport_ReturnsNoSize(string reply)
    {
        var size = CellSize.ParseResponse(reply);
        Assert.Null(size);
    }

    [Theory]
    [InlineData(80, 25, 720, 500, true)]
    [InlineData(80, 25, 0, 0, false)]
    [InlineData(0, 25, 720, 500, false)]
    [InlineData(80, 25, 79, 500, false)]
    public void FromWindow_PixelDimensions_RequiresUsableGrid(int columns, int rows, int width, int height, bool usable)
    {
        var size = CellSize.FromWindow(columns, rows, width, height);

        Assert.Equal(usable ? new CellSize(9, 20) : (CellSize?)null, size);
    }

    [Fact]
    public async Task WaitForResponseAsync_IncompleteOrLateReply_FallsBackWithoutReadingAgain()
    {
        var time = new ExpiredAfterFirstPoll();
        var input = new PendingInput();

        var size = await CellSizeProbe.WaitForResponseAsync(input, time, CancellationToken.None);

        Assert.Null(size);
        Assert.Equal(1, input.Reads);
        Assert.Equal(20.0 / 9, (size ?? CellSize.Fallback).AspectRatio);
    }

    private sealed class PendingInput : ICellSizeResponse
    {
        public int Reads { get; private set; }

        public bool TryRead(out CellSize? result)
        {
            Reads++;
            result = Reads == 1 ? null : new CellSize(8, 16);

            return result != null;
        }
    }

    private sealed class ExpiredAfterFirstPoll : TimeProvider
    {
        private int _calls;

        public override long TimestampFrequency => 1000;

        public override long GetTimestamp()
        {
            _calls++;

            return _calls <= 2 ? 0 : (long)CellSizeProbe.Timeout.TotalMilliseconds;
        }
    }
}
