namespace EastGuard.Cli;

internal sealed class AnalysisProgress : IProgress<string>, IAsyncDisposable
{
    private readonly PeriodicTimer _timer = new(TimeSpan.FromMilliseconds(100));
    private readonly Task _animation;
    private volatile string _message = "Preparing analysis...";

    private AnalysisProgress()
    {
        _animation = AnimateAsync();
    }

    public static AnalysisProgress? Start(Options options)
    {
        if (!options.ShowProgress || Console.IsOutputRedirected || Console.IsErrorRedirected ||
            Environment.GetEnvironmentVariable("TERM") == "dumb" ||
            Environment.GetEnvironmentVariable("CI") is not (null or "" or "0" or "false"))
        {
            return null;
        }

        return new AnalysisProgress();
    }

    public void Report(string value)
    {
        _message = value;
    }

    public async ValueTask DisposeAsync()
    {
        _timer.Dispose();
        await _animation;
    }

    private async Task AnimateAsync()
    {
        var line = new ProgressLine(Console.Error);

        try
        {
            // Only the timer loop writes to the terminal. Fast runs finish before the first tick.
            while (await _timer.WaitForNextTickAsync())
            {
                line.Draw(_message, Console.WindowWidth);
            }

            line.Clear(Console.WindowWidth);
        }
        catch (IOException)
        {
            // Losing the terminal must not interrupt analysis or mask its result.
        }
    }
}
