namespace EastGuard.Cli.Banner;

internal static class CellSizeProbe
{
    public const string Query = "\u001b[16t";
    public static TimeSpan Timeout { get; } = TimeSpan.FromMilliseconds(45);

    public static async Task<CellSize?> WaitForResponseAsync(
        ICellSizeResponse input, TimeProvider time, CancellationToken cancellationToken)
    {
        var start = time.GetTimestamp();

        while (time.GetElapsedTime(start) < Timeout)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (input.TryRead(out var result))
            {
                return result;
            }

            var remaining = Timeout - time.GetElapsedTime(start);

            if (remaining > TimeSpan.Zero)
            {
                var interval = TimeSpan.FromMilliseconds(5);
                await Task.Delay(remaining < interval ? remaining : interval, time, cancellationToken);
            }
        }

        return null;
    }
}

internal interface ICellSizeResponse
{
    // True means the probe is finished, including when unrelated input prevents reading the reply.
    bool TryRead(out CellSize? result);
}
