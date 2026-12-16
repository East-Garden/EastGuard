using System.Globalization;

namespace EastGuard.Cli;

internal static class Program
{
    private const string Banner = """
          .-------.
         /         \
        |   --->    |  EastGuard
         \         /
           '-----'
        """;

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
            if (!Console.IsOutputRedirected && !Console.IsErrorRedirected && !args.Contains("--json"))
            {
                var colorTerm = Environment.GetEnvironmentVariable("COLORTERM");
                var useColor = Environment.GetEnvironmentVariable("NO_COLOR") is null &&
                    Environment.GetEnvironmentVariable("TERM") != "dumb" &&
                    colorTerm is "truecolor" or "24bit";
                Console.Error.WriteLine(useColor ? $"\u001b[38;2;34;193;230m{Banner}\u001b[0m" : Banner);
                Console.Error.WriteLine();
            }

            return await Command.ExecuteAsync(args, Console.Out, cancellation.Token);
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
