using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EastGuard.Naming;

internal static class Program
{
    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true
    };

    public static async Task<int> Main(string[] args)
    {
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        using var cancellation = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            cancellation.Cancel();
        };

        return await ExecuteAsync(args, Console.Out, Console.Error, cancellation.Token);
    }

    internal static async Task<int> ExecuteAsync(string[] args, TextWriter output, TextWriter error, CancellationToken token)
    {
        try
        {
            token.ThrowIfCancellationRequested();
            var settings = Settings.Parse(args);

            if (settings.Command == "prepare")
            {
                await Suite.PrepareAsync(settings.Path, token);
                var suite = Suite.Load(settings.Path, "smoke");
                output.WriteLine(settings.Json
                    ? JsonSerializer.Serialize(new { schema = 1, complete = true, suite.Digest }, Json)
                    : $"Prepared the demo, manifests and benchmarks. SHA-256 {suite.Digest}");

                return 0;
            }

            var report = await Experiment.RunAsync(settings, token);
            token.ThrowIfCancellationRequested();
            output.WriteLine(settings.Json ? JsonSerializer.Serialize(report, Json) : report.Text());

            return 0;
        }
        catch (Exception exception) when (exception is OperationCanceledException || token.IsCancellationRequested)
        {
            error.WriteLine("Naming experiment canceled.");

            return 130;
        }
        catch (Exception exception)
        {
            error.WriteLine($"Naming experiment incomplete. {exception.Message}");

            return 2;
        }
    }
}
