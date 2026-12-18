using System.Text.Json;
using EastGuard.Analysis.Rules;
using EastGuard.Cli;
using EastGuard.Cli.Runs;
using EastGuard.Cli.Scanning;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace EastGuard.Tests;

public sealed class ExperimentalNamingTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("EastGuard-");

    private string Target => Path.Combine(_folder.FullName, "Sample.csproj");

    [Theory]
    [InlineData("--experimental-naming", "false", false, true)]
    [InlineData("--no-experimental-naming", "1", true, false)]
    [InlineData(null, "True", false, true)]
    [InlineData(null, "0", true, false)]
    [InlineData(null, null, true, true)]
    [InlineData(null, "", false, false)]
    public void Resolve_PrioritizesCommandOverEnvironmentThenFile(
        string? flag, string? environment, bool configured, bool expected)
    {
        var config = Path.Combine(_folder.FullName, ".egconfig");
        File.WriteAllText(config, JsonSerializer.Serialize(new { experimentalNaming = configured }));
        var options = Options.Parse(flag == null ? ["analyze", Target] : ["analyze", Target, flag]);
        var run = CreateRun();

        var resolved = NamingConfiguration.Resolve(run, options.ExperimentalNaming, environment);
        Assert.Equal(expected, resolved);
        Assert.Equal(flag == null && string.IsNullOrEmpty(environment), run.Inputs.ContainsKey(config));
    }

    [Fact]
    public void Resolve_UsesNearestFileAndTracksAdditionReplacementAndRemoval()
    {
        const string enabled = """{"experimentalNaming":true}""";
        const string disabled = """{"experimentalNaming":false}""";
        File.WriteAllText(Path.Combine(_folder.FullName, ".egconfig"), enabled);
        var directory = _folder.CreateSubdirectory("App");
        var target = Path.Combine(directory.FullName, "App.csproj");
        var closer = Path.Combine(directory.FullName, ".egconfig");
        var run = new AnalysisRun { Target = target, Scope = "workspace" };

        var inherited = NamingConfiguration.Resolve(run, null, null);
        Assert.True(inherited);
        var initialStatus = InputHash.GetStatus(run);
        Assert.Equal("knownInputsOnly", initialStatus);

        File.WriteAllText(closer, disabled);
        var nearerStatus = InputHash.GetStatus(run);
        Assert.Equal("stale", nearerStatus);

        run = new AnalysisRun { Target = target, Scope = "workspace" };
        var directorySetting = NamingConfiguration.Resolve(run, null, null);
        Assert.False(directorySetting);

        File.WriteAllText(target + ".egconfig", enabled);
        var projectStatus = InputHash.GetStatus(run);
        Assert.Equal("stale", projectStatus);

        run = new AnalysisRun { Target = target, Scope = "workspace" };
        var projectSetting = NamingConfiguration.Resolve(run, null, null);
        Assert.True(projectSetting);

        File.WriteAllText(target + ".egconfig", disabled);
        var changedStatus = InputHash.GetStatus(run);
        Assert.Equal("stale", changedStatus);

        File.Delete(target + ".egconfig");
        var deletedStatus = InputHash.GetStatus(run);
        Assert.Equal("stale", deletedStatus);
    }

    [Theory]
    [InlineData(true, "knownInputsOnly")]
    [InlineData(false, "stale")]
    public void RecordDocuments_AdditionalConfigPreservesResolvedInput(bool enabled, string expected)
    {
        var config = Path.Combine(_folder.FullName, ".egconfig");
        File.WriteAllText(config, """{"experimentalNaming":true}""");
        var run = CreateRun();
        var resolved = NamingConfiguration.Resolve(run, null, null);
        Assert.True(resolved);
        var original = run.Inputs[config];
        var content = JsonSerializer.Serialize(new { experimentalNaming = enabled });
        File.WriteAllText(config, content);
        using var workspace = new AdhocWorkspace();
        var project = workspace.AddProject("Sample", LanguageNames.CSharp)
            .AddAdditionalDocument(".egconfig", content, filePath: config).Project;

        WorkspaceScan.RecordDocuments(project, run);

        Assert.Equal(original, run.Inputs[config]);
        var status = InputHash.GetStatus(run);
        Assert.Equal(expected, status);
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("[]")]
    [InlineData("{\"experimentalNaming\":1}")]
    [InlineData("{\"experimentalNaming\":null}")]
    [InlineData("{\"experimentalNaming\":\"false\"}")]
    [InlineData("{\"experimentaNaming\":true}")]
    [InlineData("{\"experimentalNaming\":true,\"experimentalNaming\":false}")]
    public void Resolve_RejectsInvalidConfiguration(string json)
    {
        File.WriteAllText(Target + ".egconfig", json);

        var invalidConfig = CreateRun();
        var invalidEnvironment = CreateRun();
        var explicitSetting = CreateRun();

        Assert.Throws<InvalidDataException>(() => NamingConfiguration.Resolve(invalidConfig, null, null));
        Assert.Throws<InvalidDataException>(() => NamingConfiguration.Resolve(invalidEnvironment, null, "maybe"));
        var resolved = NamingConfiguration.Resolve(explicitSetting, true, "maybe");
        Assert.True(resolved);
    }

    [Fact]
    public async Task Show_UsesSavedReviewsAndCurrentAnalysisRebindsWithReusedSyntax()
    {
        var tree = CSharpSyntaxTree.ParseText("""
            namespace Example;
            class Quantity
            {
                public int Increment(int x) => x - 1;
            }
            """, path: Path.Combine(_folder.FullName, "Quantity.cs"));
        var compilation = CSharpCompilation.Create("Example", [tree],
            [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)]);
        var input = new SourceInput((CompilationUnitSyntax)tree.GetRoot(),
            new EastGuard.Cli.Runs.ProjectInfo(Target, "Sample", "net10.0", 1),
            new FileStyle(null, null, null), compilation.GetSemanticModel(tree));
        var original = CreateRun();
        new SourceScan(original, null).Analyze(input, default);
        var enabled = CreateRun();
        enabled.ExperimentalNaming = true;
        new SourceScan(enabled, original).Analyze(input, default);
        var disabled = CreateRun();
        new SourceScan(disabled, enabled).Analyze(input, default);

        Assert.Equal(1, enabled.CacheHits);
        Assert.Equal(1, disabled.CacheHits);
        Assert.DoesNotContain(original.Findings, f => f.Rule == "EXP-NAM-001");
        Assert.DoesNotContain(disabled.Findings, f => f.Rule == "EXP-NAM-001");
        var review = Assert.Single(enabled.Findings, f => f.Rule == "EXP-NAM-001");
        Assert.Equal("review", review.Kind);
        Assert.Equal("EG0901", review.Id);
        Assert.Equal("net10.0", review.Framework);
        var evidence = Assert.Single(review.Evidence!);
        Assert.Equal(4, evidence.Line);
        Assert.Equal("x - 1".Length, evidence.Length);
        var store = new RunStore(_folder.FullName);
        var id = store.Save(enabled);
        using var output = new StringWriter();
        var exit = await Command.ExecuteAsync(["show", "--store", _folder.FullName, "--json",
            "--rule", "EG0901"], output, null, default);
        Assert.Equal(0, exit);
        using var json = JsonDocument.Parse(output.ToString());
        var result = json.RootElement;
        Assert.True(result.GetProperty("experimentalNaming").GetBoolean());
        Assert.True(result.GetProperty("ruleChecked").GetBoolean());
        Assert.Equal(3, result.GetProperty("checkedExperimentalRules").GetInt32());
        Assert.Equal(271, result.GetProperty("totalRules").GetInt32());
        var finding = Assert.Single(result.GetProperty("findings").EnumerateArray());
        Assert.Equal("EXP-NAM-001", finding.GetProperty("rule").GetString());
        Assert.Equal(1, finding.GetProperty("evidence").GetArrayLength());
        var saved = store.Get(id);
        Assert.Throws<InvalidDataException>(() => Report.Compare(saved, new SavedRun("off", disabled),
            true, output));
    }

    [Fact]
    public async Task Analyze_StandaloneInputExplainsMissingSymbols()
    {
        var file = Path.Combine(_folder.FullName, "Sample.cs");
        File.WriteAllText(file, "class Example { int Increment(int x) => x - 1; }");
        var options = Options.Parse(["analyze", file, "--experimental-naming"]);
        var run = await AnalysisRunner.AnalyzeAsync(options, null, null, null, default);

        Assert.True(run.Complete);
        Assert.False(run.ExperimentalNaming);
        Assert.Contains(run.Notes, note => note.Contains("requires project symbols"));
        Assert.DoesNotContain(run.Findings, f => f.Rule == "EXP-NAM-001");
    }

    public void Dispose() => _folder.Delete(recursive: true);

    private AnalysisRun CreateRun() => new() { Target = Target, Scope = "workspace" };
}
