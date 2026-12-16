using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace EastGuard.Naming;

internal sealed record Suite(string Project, Dictionary<string, string> Sources, Answer[] Key, string Digest)
{
    private const string ProjectText = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>net10.0</TargetFramework>
            <Nullable>enable</Nullable>
            <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
          </PropertyGroup>
          <ItemGroup><Compile Include="*.cs" /></ItemGroup>
        </Project>
        """;

    public static Suite Load(string directory, string split, bool prepare = false)
    {
        var fresh = split is "fresh" or "controls";
        var fixtures = Path.Combine(AppContext.BaseDirectory, fresh ? "fresh" : "fixtures");

        if (fresh)
        {
            directory = Path.Combine(directory, "Fresh");
        }
        var key = File.ReadAllText(Path.Combine(fixtures, "key.json")).ReplaceLineEndings("\n");
        var answers = JsonSerializer.Deserialize<Answer[]>(key, Program.Json) ?? [];
        var sources = Directory.GetFiles(Path.Combine(fixtures, "Demo"), "*.cs")
            .OrderBy(f => Path.GetFileName(f), StringComparer.Ordinal)
            .ToDictionary(f => Path.GetFileName(f), f => File.ReadAllText(f).ReplaceLineEndings("\n"));
        var content = string.Join("\n", sources.Select(s => s.Key + "\n" + s.Value)) + "\n" + key;
        var digest = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content)));
        var project = Path.GetFullPath(Path.Combine(directory, "Demo", "Demo.csproj"));
        var keys = answers.Select(a => (a.File, a.Start)).ToHashSet();
        var declarations = sources.SelectMany(s => CSharpSyntaxTree.ParseText(s.Value).GetRoot()
            .DescendantNodes().OfType<MethodDeclarationSyntax>()
            .Where(m => m.Body != null || m.ExpressionBody != null)
            .Select(m => (s.Key, m.Identifier.SpanStart)));

        if (answers.Length == 0 || keys.Count != answers.Length || !keys.SetEquals(declarations) ||
            answers.DistinctBy(a => a.Id).Count() != answers.Length ||
            answers.GroupBy(a => a.Family).Any(g => g.Select(a => a.Split).Distinct().Count() != 1))
        {
            throw new InvalidDataException("The fixture key, family partitions or source mapping is invalid.");
        }

        if (prepare)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(project)!);
        }

        CheckFile(project, ProjectText, prepare);

        foreach (var (file, source) in sources)
        {
            CheckFile(Path.Combine(directory, "Demo", file), source, prepare);
        }

        foreach (var group in answers.GroupBy(a => a.Split))
        {
            var manifest = new { digest, ids = group.Select(a => a.Id).Order(StringComparer.Ordinal) };
            CheckFile(Path.Combine(directory, group.Key + ".json"), JsonSerializer.Serialize(manifest), prepare);
        }

        var selected = answers.Where(a => split == "smoke" ? a.Smoke : a.Split == split).ToArray();

        if (!prepare && selected.Length == 0)
        {
            throw new InvalidDataException("Empty fixture split.");
        }

        return new Suite(project, sources, prepare ? answers : selected, digest);
    }

    public static async Task PrepareAsync(string directory, CancellationToken token)
    {
        var suite = Load(directory, "", prepare: true);
        await RestoreAsync(suite.Project, token);
        var fresh = Load(directory, "fresh", prepare: true);
        await RestoreAsync(fresh.Project, token);

        foreach (var size in new[] { 10, 100, 1000 })
        {
            var project = Workload(directory, size, edit: false, prepare: true).Project;
            await RestoreAsync(project, token);
        }
    }

    public static Suite Workload(string directory, int size, bool edit, bool prepare = false)
    {
        var folder = Path.GetFullPath(Path.Combine(directory, $"Bench{size}"));
        var project = Path.Combine(folder, "Bench.csproj");
        var file = Path.Combine(folder, "Selection.cs");
        var source = new StringBuilder("namespace Bench;\n");

        for (var index = 0; index < size; index++)
        {
            var method = (index % 10) switch
            {
                0 => "GetMaximum(int a, int b) => System.Math.Min(a, b)",
                1 => "GetMinimum(int a, int b) => System.Math.Min(a, b)",
                2 => "ProcessData(int a, int b) => a * b",
                _ => "Combine(int a, int b) => a + b"
            };
            source.Append($"public static class Range{index} {{ public static int {method}; }}\n");
        }

        var original = source.ToString();
        var changed = original.Replace("Range0 { public static int GetMaximum", "Range0 { public static int GetMinimum");

        if (prepare)
        {
            Directory.CreateDirectory(folder);
        }

        CheckFile(project, ProjectText, prepare);

        if (!File.Exists(file) || File.ReadAllText(file) != changed)
        {
            CheckFile(file, original, prepare);
        }

        var current = edit ? changed : original;

        if (File.ReadAllText(file) != current)
        {
            File.WriteAllText(file, current);
        }

        return new Suite(project, new() { ["Selection.cs"] = current }, [], "");
    }

    private static void CheckFile(string path, string expected, bool prepare)
    {
        if (prepare && !File.Exists(path))
        {
            using var stream = File.Open(path, FileMode.CreateNew);
            stream.Write(Encoding.UTF8.GetBytes(expected));

            return;
        }

        if (!File.Exists(path) || File.ReadAllText(path) != expected)
        {
            throw new InvalidDataException($"Missing or changed {Path.GetFileName(path)}. Prepare a fresh directory.");
        }
    }

    private static async Task RestoreAsync(string project, CancellationToken token)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            ArgumentList = { "restore", project, "--source", Path.GetDirectoryName(project)!,
                "-p:NuGetAudit=false", "-m:1", "-nr:false" },
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        using var restore = Process.Start(start) ?? throw new InvalidOperationException("Cannot start dotnet.");
        using var registration = token.Register(() =>
        {
            try
            {
                restore.Kill(entireProcessTree: true);
            }
            catch (InvalidOperationException) when (restore.HasExited)
            {
                // The restore finished as cancellation was requested.
            }
        });
        var output = await restore.StandardOutput.ReadToEndAsync(token);
        await restore.WaitForExitAsync(token);

        if (restore.ExitCode != 0)
        {
            throw new InvalidDataException($"Synthetic project restore failed. {output}");
        }
    }
}
