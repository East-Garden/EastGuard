using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace EastGuard.Cli;

internal static class Program
{
    private const int BannerWidth = 106;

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
                WriteBanner();
                Console.Error.WriteLine();
            }

            return await Command.ExecuteAsync(args, Console.Out, ProfilePrompt.ForConsole(), cancellation.Token);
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

    private static void WriteBanner()
    {
        if (Console.WindowWidth is > 0 and < BannerWidth || Console.OutputEncoding.CodePage != Encoding.UTF8.CodePage)
        {
            Console.Error.WriteLine("EastGuard");

            return;
        }

        using var stream = typeof(Program).Assembly.GetManifestResourceStream("EastGuard.ConsoleBanner")
            ?? throw new InvalidOperationException("The console banner resource is missing.");
        using var reader = new StreamReader(stream);
        var banner = reader.ReadToEnd().TrimEnd('\r', '\n');
        var colorTerm = Environment.GetEnvironmentVariable("COLORTERM");
        var useColor = Environment.GetEnvironmentVariable("NO_COLOR") is null
            && Environment.GetEnvironmentVariable("TERM") != "dumb"
            && colorTerm is "truecolor" or "24bit";
        Console.Error.WriteLine(useColor ? banner : Regex.Replace(banner, @"\x1b\[[0-9;]*m", ""));
    }
}
