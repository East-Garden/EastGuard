using System.Globalization;
using EastGuard.Naming.Roslyn;

namespace EastGuard.Naming;

internal sealed record Settings(
    string Command, string Path, string Provider, string? Directory, string Split,
    double? Threshold, int Size, int Repeat, bool Json, bool CompilerOnly = false, Change Changes = Change.None)
{
    public static Settings Parse(string[] args)
    {
        if (args.Length < 2 || args[0] is not ("prepare" or "analyze" or "evaluate" or "benchmark"))
        {
            throw new ArgumentException("Choose prepare --out DIR, analyze PROJECT, evaluate DIR or benchmark DIR.");
        }

        var command = args[0];
        var values = new Dictionary<string, string>();

        for (var index = command == "prepare" ? 1 : 2; index < args.Length; index++)
        {
            var key = args[index];
            var flag = key == "--json" || command == "evaluate" && key == "--compiler-only";

            if (!flag && (++index >= args.Length || args[index].StartsWith("--") || string.IsNullOrWhiteSpace(args[index])))
            {
                throw new ArgumentException("Missing option value.");
            }

            if (!values.TryAdd(key, flag ? "true" : args[index]))
            {
                throw new ArgumentException("Duplicate option.");
            }
        }

        var json = values.Remove("--json");

        if (command == "prepare" && values.Remove("--out", out var output) && values.Count == 0)
        {
            return new Settings(command, output, "", null, "", null, 0, 0, json);
        }

        var target = args[1];
        var provider = values.GetValueOrDefault("--provider", "roslyn");
        values.Remove("--provider");
        var split = command;

        if (command == "prepare" || command == "analyze" &&
            System.IO.Path.GetExtension(target).ToLowerInvariant() is not (".csproj" or ".sln" or ".slnx"))
        {
            throw new ArgumentException("Use prepare --out DIR or analyze a trusted .csproj, .sln or .slnx.");
        }

        if (command == "evaluate" && (!values.Remove("--split", out split) ||
            split is not ("development" or "calibration" or "test" or "noise" or "smoke" or "fresh" or "controls")))
        {
            throw new ArgumentException("Choose --split development, calibration, test, noise, smoke, fresh or controls.");
        }

        var size = 0;
        var repeat = 0;

        if (command == "benchmark")
        {
            if (!values.Remove("--size", out var count) || !int.TryParse(count, out size) ||
                size is not (10 or 100 or 1000) || values.Remove("--repeat", out var runs) &&
                (!int.TryParse(runs, out repeat) || repeat is < 0 or > 100))
            {
                throw new ArgumentException("Choose --size 10, 100 or 1000 and optionally --repeat 0 through 100.");
            }
        }

        string? directory = null;
        double? threshold = null;
        var changes = Change.None;

        if (provider == "roslyn-next")
        {
            changes = command == "evaluate" && values.Remove("--changes", out var selected)
                ? Refinement.Parse(selected)
                : Refinement.Enabled;
        }
        else if (provider is "laya" or "independent" or "hybrid" or "unixcoder")
        {
            if (provider == "unixcoder" && command == "analyze")
            {
                throw new ArgumentException("UniXcoder accepts only the built-in synthetic evaluation and benchmark.");
            }

            if (!values.Remove("--model-dir", out directory) || directory.Contains("://") ||
                directory.Replace('\\', '/').StartsWith("//") || !System.IO.Directory.Exists(directory))
            {
                throw new ArgumentException("Supply an existing local --model-dir.");
            }

            directory = System.IO.Path.GetFullPath(directory);

            if (values.Remove("--threshold", out var value))
            {
                if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ||
                    !double.IsFinite(number) || number > 1 || number < (provider == "unixcoder" ? -1 : 0))
                {
                    throw new ArgumentException("Invalid --threshold.");
                }

                threshold = number;
            }
            else if (provider != "unixcoder")
            {
                threshold = 0.5;
            }
            else if (command == "evaluate" && split != "calibration")
            {
                throw new ArgumentException("Supply the frozen --threshold from UniXcoder calibration.");
            }
        }
        else if (provider != "roslyn" && !(provider == "none" && command == "benchmark"))
        {
            throw new ArgumentException("Choose roslyn, roslyn-next, laya, independent, hybrid or unixcoder.");
        }

        var compilerOnly = command == "evaluate" && values.Remove("--compiler-only");

        if (values.Count != 0)
        {
            throw new ArgumentException("Unknown or misplaced option.");
        }

        return new Settings(command, target, provider, directory, split, threshold, size, repeat, json, compilerOnly,
            changes);
    }
}
