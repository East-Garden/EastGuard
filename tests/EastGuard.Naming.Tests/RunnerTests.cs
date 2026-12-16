using System.Diagnostics;
using System.Text.Json;
using EastGuard.Naming.Roslyn;

namespace EastGuard.Naming.Tests;

public sealed class RunnerTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("naming-tests-").FullName;

    [Theory]
    [InlineData("analyze File.cs")]
    [InlineData("analyze Page.razor")]
    [InlineData("analyze No.csproj --provider hosted")]
    [InlineData("analyze No.csproj --provider laya --model-dir https://example.invalid")]
    [InlineData("analyze No.csproj --provider unixcoder")]
    [InlineData("analyze No.csproj --model-dir .")]
    [InlineData("analyze No.csproj --json --json")]
    [InlineData("benchmark demo --size 10 --provider none --compiler-only false")]
    [InlineData("analyze No.csproj --compiler-only false")]
    [InlineData("evaluate demo --split missing")]
    [InlineData("evaluate demo --split test --provider roslyn-next --changes C1,Sets")]
    [InlineData("evaluate demo --split test --provider roslyn-next --changes 1")]
    [InlineData("analyze No.csproj --provider roslyn-next --changes All")]
    [InlineData("evaluate demo --split fresh --provider roslyn --changes V2")]
    [InlineData("evaluate demo --split test --provider unixcoder --model-dir .")]
    [InlineData("evaluate demo --compiler-only --provider laya --model-dir . --threshold NaN")]
    public async Task InvalidArgumentsNeverPublishResults(string args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var exit = await Program.ExecuteAsync(args.Split(' '), output, error, default);

        Assert.Equal(2, exit);
        Assert.Empty(output.ToString());
        Assert.NotEmpty(error.ToString());
    }

    [Fact]
    public async Task CancellationDiscardsResults()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var exit = await Program.ExecuteAsync(["analyze", "Input.csproj"], output, error, new CancellationToken(true));

        Assert.Equal(130, exit);
        Assert.Empty(output.ToString());
    }

    [Fact]
    public async Task SyntheticDemoPreservesEvidenceAndRejectsChangedFiles()
    {
        Suite.Load(_root, "", prepare: true);
        var settings = Settings.Parse(["evaluate", _root, "--split", "smoke", "--compiler-only"]);
        var report = await Experiment.RunAsync(settings, default);
        Assert.Equal(24, report.Counts.Methods);
        Assert.Equal(0, report.Evaluation!.EvidenceMismatches);
        Assert.Contains(report.Reviews, review => review.Rule == "EXP-NAM-002" &&
            review.Reason.Contains("Order.Status") && review.Reason.Contains("UpdateAsync"));
        Assert.DoesNotContain(report.Reviews, review => review.Symbol.Contains("ValidateAndSaveAsync"));
        Assert.DoesNotContain(report.Reviews, review => review.Symbol.Contains("GetMaximum(long"));
        Assert.All(report.Reviews, review => Assert.Contains(review.Reason, report.Text()));

        var file = Path.Combine(_root, "Demo/Samples.cs");
        File.AppendAllText(file, "// Changed");
        await Assert.ThrowsAsync<InvalidDataException>(() => Experiment.RunAsync(settings, default));
    }

    [Fact]
    public async Task BoundRunnerDistinguishesVariantsRebindsAndChecksFreshness()
    {
        CreateWorkspace();
        var project = Path.Combine(_root, "Demo.slnx");
        await RunAsync(0, "restore", project, "--source", _root, "-p:NuGetAudit=false", "-m:1", "-nr:false");
        var first = await AnalyzeAsync(project);
        var repeated = await AnalyzeAsync(project);
        Assert.Equal(first.GetProperty("reviews").GetRawText(), repeated.GetProperty("reviews").GetRawText());
        var reviews = first.GetProperty("reviews").EnumerateArray().ToArray();
        Assert.Equal(3, reviews.Length);
        Assert.Equal(3, reviews.Select(r => (r.GetProperty("project").GetString(),
            r.GetProperty("framework").GetString())).Distinct().Count());
        Assert.All(reviews, review =>
        {
            Assert.Equal("Shared.cs", review.GetProperty("file").GetString());
            Assert.Equal("EXP-NAM-002", review.GetProperty("rule").GetString());
            Assert.Equal(3, review.GetProperty("identifier").GetProperty("line").GetInt32());
        });
        Assert.True(first.GetProperty("skips").GetProperty("generatedFiles").GetInt32() >= 2);
        Assert.Equal(2, first.GetProperty("skips").GetProperty("migrationFiles").GetInt32());
        var candidate = new Workspace(project, "analyze", null, Change.Current);
        await candidate.LoadAsync(false, default);
        var extra = candidate.Methods.Where(m => m.Refinement?.Change == Change.Current).ToArray();
        Assert.Equal(3, extra.Length);
        Assert.Equal(2, extra.Select(m => m.Framework).Distinct().Count());
        Assert.All(extra, m => Assert.Equal(Label.Write, RoslynClassifier.PredictLocal(m).Label));
        var text = await RunAsync(0, typeof(Program).Assembly.Location, "analyze", project);
        Assert.Contains(reviews[0].GetProperty("reason").GetString()!, text);
        Assert.Empty(Directory.GetFiles(_root, "*.eastguard.json", SearchOption.AllDirectories));

        var scan = new Workspace(project, "analyze", null);
        await scan.LoadAsync(false, default);
        scan.VerifyFresh();
        var dependency = Path.Combine(_root, "Lib/Model.cs");
        var original = File.ReadAllText(dependency);
        File.WriteAllText(dependency, original.Replace("class Item", "struct Item"));
        Assert.Throws<InvalidDataException>(scan.VerifyFresh);

        var changed = new Workspace(project, "analyze", null);
        await changed.LoadAsync(false, default);
        Assert.All(changed.Methods, m => Assert.Equal(Label.Clear, RoslynClassifier.Predict(m.Input).Label));
        Assert.Empty((await AnalyzeAsync(project)).GetProperty("reviews").EnumerateArray());

        File.WriteAllText(dependency, original);
        File.WriteAllText(Path.Combine(_root, ".editorconfig"), "root = true\n[Shared.cs]\ngenerated_code = true");
        var configured = new Workspace(project, "analyze", null);
        await configured.LoadAsync(false, default);
        Assert.Empty(configured.Methods);
        Assert.Empty((await AnalyzeAsync(project)).GetProperty("reviews").EnumerateArray());

        File.AppendAllText(dependency, " class Broken { MissingType Value; }");
        var result = await RunAsync(2, typeof(Program).Assembly.Location, "analyze", project, "--json");
        Assert.Empty(result);
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private void CreateWorkspace()
    {
        Directory.CreateDirectory(Path.Combine(_root, "App"));
        Directory.CreateDirectory(Path.Combine(_root, "Lib"));
        File.WriteAllText(Path.Combine(_root, "Demo.slnx"), """
            <Solution>
              <Project Path="App/App.csproj" />
              <Project Path="Lib/Lib.csproj" />
            </Solution>
            """);
        File.WriteAllText(Path.Combine(_root, "App/App.csproj"), """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><TargetFrameworks>net10.0;net10.0-windows</TargetFrameworks></PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="../Lib/Lib.csproj" />
                <Compile Include="../Shared.cs" Link="Shared.cs" />
              </ItemGroup>
            </Project>
            """);
        File.WriteAllText(Path.Combine(_root, "Lib/Lib.csproj"), """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <AssemblyName>Microsoft.EntityFrameworkCore.Relational</AssemblyName>
              </PropertyGroup>
              <ItemGroup><Compile Include="../Shared.cs" Link="Shared.cs" /></ItemGroup>
            </Project>
            """);
        File.WriteAllText(Path.Combine(_root, "Shared.cs"), """
            internal class Reader
            {
                public bool IsReady(Item item) { item.Enabled = true; return item.Enabled; }
                private int _index;
                public int CurrentIndex() => ++_index;
            }
            """);
        File.WriteAllText(Path.Combine(_root, "Lib/Model.cs"), """
            public class Item { public bool Enabled; }
            namespace Microsoft.EntityFrameworkCore.Migrations { public class Migration { } }
            """);
        File.WriteAllText(Path.Combine(_root, "App/Code.g.cs"),
            "class Generated { int GetMaximum() => System.Math.Min(1, 2); }");
        File.WriteAllText(Path.Combine(_root, "App/Initial.cs"), """
            namespace Demo;
            partial class Initial : Microsoft.EntityFrameworkCore.Migrations.Migration
            {
                int GetMaximum() => System.Math.Min(1, 2);
            }
            """);
        File.WriteAllText(Path.Combine(_root, "App/Initial.Designer.cs"), "namespace Demo; partial class Initial { }");
    }

    private async Task<JsonElement> AnalyzeAsync(string project)
    {
        var json = await RunAsync(0, typeof(Program).Assembly.Location, "analyze", project, "--json");

        return JsonSerializer.Deserialize<JsonElement>(json);
    }

    private async Task<string> RunAsync(int expectedExit, params string[] args)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = _root,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        // A reusable build node can keep redirected pipes open after the command exits on Unix.
        start.Environment["MSBUILDDISABLENODEREUSE"] = "1";

        foreach (var arg in args)
        {
            start.ArgumentList.Add(arg);
        }

        using var process = Process.Start(start)!;
        using var limit = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var stdout = process.StandardOutput.ReadToEndAsync(limit.Token);
        var stderr = process.StandardError.ReadToEndAsync(limit.Token);

        try
        {
            await process.WaitForExitAsync(limit.Token);
            var error = await stderr;
            Assert.True(process.ExitCode == expectedExit, $"Exit {process.ExitCode}, expected {expectedExit}. {error}");

            return await stdout;
        }
        catch (OperationCanceledException) when (limit.IsCancellationRequested)
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }

            throw new TimeoutException($"Timed out running dotnet {string.Join(" ", args)}.");
        }
    }
}
