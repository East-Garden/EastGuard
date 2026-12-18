using System.Globalization;
using EastGuard.Cli.Banner;

namespace EastGuard.Cli;

internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        using var cancellation = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            cancellation.Cancel();
        };

        try
        {
            var options = Options.Parse(args);

            if (options.Command is not ("version" or "update"))
            {
                await ConsoleBanner.TryWriteAsync(options, cancellation.Token);
            }

            var prompt = ProfilePrompt.ForConsole();
            var result = await Command.ExecuteAsync(options, Console.Out, prompt, cancellation.Token);

            if (!cancellation.IsCancellationRequested)
            {
                ReportBrowser.TryOpen(options);
            }

            return result;
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
        {
            Console.Error.WriteLine("The command timed out. Try again later.");

            return 2;
        }
        catch (OperationCanceledException)
        {
            Console.Error.WriteLine("Run canceled. Saved results may reflect earlier inputs.");

            return 130;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"EastGuard could not complete the command. {exception.Message}");

            return 2;
        }
    }
}
