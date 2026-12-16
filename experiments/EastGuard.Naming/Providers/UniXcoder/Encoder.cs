using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace EastGuard.Naming.Providers.UniXcoder;

internal sealed record Pair(string Id, string Name, string Body)
{
    public static Pair Mask(string id, MethodDeclarationSyntax method)
    {
        var name = method.Identifier.ValueText;
        var words = Regex.Replace(name, @"(?<=[\p{Ll}\d])(?=\p{Lu})|(?<=\p{Lu})(?=\p{Lu}\p{Ll})|_+", " ");
        var body = (SyntaxNode?)method.Body ?? method.ExpressionBody!.Expression;
        var tokens = body.DescendantTokens()
            .Select(t => t.Parent is LiteralExpressionSyntax || t.IsKind(SyntaxKind.InterpolatedStringTextToken)
                ? "value"
                : t.ValueText == name ? "self" : t.Text);

        return new Pair(id, words.ToLowerInvariant(), string.Join(" ", tokens));
    }
}

internal sealed record Similarity(string Id, [property: JsonRequired] double Cosine, int NameTokens, int BodyTokens);

internal sealed class Encoder : IDisposable
{
    public const string Revision = "5604afdc964f6c53782a6813140ade5216b99006";
    private readonly Process _worker;
    private Process? _interpreter;

    private Encoder(Process worker) => _worker = worker;

    public long PeakBytes
    {
        get
        {
            // A Windows virtual environment may start a launcher with a separate interpreter child.
            _interpreter!.Refresh();

            return _interpreter.PeakWorkingSet64;
        }
    }

    public static async Task<Encoder> OpenAsync(string directory, CancellationToken token)
    {
        var python = Environment.GetEnvironmentVariable("EASTGUARD_PYTHON");

        if (string.IsNullOrEmpty(python) || !Path.IsPathFullyQualified(python) || !File.Exists(python))
        {
            throw new InvalidDataException("Set EASTGUARD_PYTHON to the trusted virtual environment interpreter.");
        }

        var start = new ProcessStartInfo(python)
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            ArgumentList =
            {
                "-I", "-X", "utf8", Path.Combine(AppContext.BaseDirectory, "Providers/UniXcoder/encode.py"), directory
            }
        };
        var worker = Process.Start(start) ?? throw new InvalidOperationException("Failed to start the CPU encoder.");
        var encoder = new Encoder(worker);

        try
        {
            worker.BeginErrorReadLine();
            var ready = await worker.StandardOutput.ReadLineAsync(token);

            if (ready == null || !ready.StartsWith("ready ", StringComparison.Ordinal) ||
                !int.TryParse(ready[6..], out var pid))
            {
                throw new InvalidDataException("Check UniXcoder hashes, tokenizer and pinned Python dependencies.");
            }

            encoder._interpreter = Process.GetProcessById(pid);

            return encoder;
        }
        catch
        {
            encoder.Dispose();
            throw;
        }
    }

    public async Task<Similarity[]> RankAsync(IEnumerable<Pair> pairs, CancellationToken token)
    {
        var output = new List<Similarity>();

        foreach (var batch in pairs.Chunk(8))
        {
            token.ThrowIfCancellationRequested();
            var json = JsonSerializer.Serialize(batch, JsonSerializerOptions.Web);
            await _worker.StandardInput.WriteLineAsync(json.AsMemory(), token);
            var line = await _worker.StandardOutput.ReadLineAsync(token);
            var scores = JsonSerializer.Deserialize<Similarity[]>(line ?? "null", JsonSerializerOptions.Web);

            if (scores == null || !scores.Select(s => s.Id).SequenceEqual(batch.Select(p => p.Id)) ||
                scores.Any(s => !double.IsFinite(s.Cosine) || s.Cosine is < -1 or > 1 ||
                    s.NameTokens is < 4 or > 512 || s.BodyTokens is < 4 or > 512))
            {
                throw new InvalidDataException("Incomplete or invalid UniXcoder batch. Check the input token limit.");
            }

            output.AddRange(scores);
        }

        return [.. output];
    }

    public void Dispose()
    {
        _interpreter?.Dispose();

        try
        {
            _worker.Kill(entireProcessTree: true);
            _worker.WaitForExit();
        }
        catch (InvalidOperationException) when (_worker.HasExited)
        {
            // The interpreter may already have stopped after a failed batch or cancellation.
        }

        _worker.Dispose();
    }
}
