using EastGuard.Cli.Runs;
using EastGuard.Cli.Scanning;
using Microsoft.CodeAnalysis;

namespace EastGuard.Tests;

public sealed class ArchitectureCheckTests : IDisposable
{
    private readonly AdhocWorkspace _workspace = new();
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("EastGuard-");
    private readonly AnalysisRun _run = new() { Target = "Sample.slnx", Scope = "workspace" };

    private string Profile => Path.Combine(_folder.FullName, "roles.json");

    [Fact]
    public void Analyze_DirectAndIndirectReference_ReportsOnlyTheShortestPath()
    {
        var client = AddProject("Client", "ui/Client.csproj");
        var bridge = AddProject("Bridge", "Bridge.csproj");
        var services = AddProject("Services", "Services.csproj");
        var solution = _workspace.CurrentSolution
            .AddProjectReference(client, new ProjectReference(bridge))
            .AddProjectReference(bridge, new ProjectReference(services))
            .AddProjectReference(client, new ProjectReference(services));
        File.WriteAllText(Profile, """
            {
              "projects": {
                "ui/Client.csproj": "presentation",
                "Bridge.csproj": "other",
                "Services.csproj": "application"
              }
            }
            """);

        var count = ArchitectureCheck.Analyze(solution, Profile, _run, CancellationToken.None);

        Assert.Equal(1, count);
        Assert.Empty(_run.Issues);
        var profileHash = InputHash.Read(Profile);
        Assert.Equal(profileHash, _run.Inputs[Profile]);
        var finding = Assert.Single(_run.Findings);
        Assert.Equal("EG0011", finding.Id);
        Assert.Equal("ARK-02", finding.Rule);
        Assert.Equal("violation", finding.Kind);
        Assert.Equal("Client", finding.Project);
        Assert.Equal(Path.Combine(_folder.FullName, "ui", "Client.csproj"), finding.File);
        Assert.Equal(finding.File, finding.ProjectPath);
        Assert.Equal((1, 1, 0), (finding.Line, finding.Column, finding.Length));
        Assert.Contains("ui/Client.csproj -> Services.csproj", finding.Message);
        Assert.DoesNotContain("Bridge", finding.Message);
    }

    [Fact]
    public void Analyze_TransitiveReferencesWithEqualNames_DistinguishesPathsAndDestinations()
    {
        var client = AddProject("Client", "Client.csproj");
        var first = AddProject("Core", "a/Core.csproj");
        var second = AddProject("Core", "b/Core.csproj");
        var third = AddProject("Core", "c/Core.csproj");
        var solution = _workspace.CurrentSolution
            .AddProjectReference(client, new ProjectReference(first))
            .AddProjectReference(first, new ProjectReference(second))
            .AddProjectReference(second, new ProjectReference(third));
        File.WriteAllText(Profile, """
            {
              "projects": {
                "Client.csproj": "presentation",
                "a/Core.csproj": "other",
                "b/Core.csproj": "application",
                "c/Core.csproj": "application"
              }
            }
            """);

        var count = ArchitectureCheck.Analyze(solution, Profile, _run, CancellationToken.None);

        Assert.Equal(1, count);
        Assert.Empty(_run.Issues);
        Assert.Equal(2, _run.Findings.Count);
        Assert.Contains("Client.csproj -> a/Core.csproj -> b/Core.csproj.", _run.Findings[0].Message);
        Assert.Contains("b/Core.csproj -> c/Core.csproj.", _run.Findings[1].Message);
    }

    [Fact]
    public void Analyze_StartupRegistersServicesAndClientUsesContracts_AllowsBoth()
    {
        var startup = AddProject("Startup", "Host.csproj");
        var client = AddProject("Client", "Client.csproj");
        var contracts = AddProject("Contracts", "Contracts.csproj");
        var services = AddProject("Services", "Services.csproj");
        var solution = _workspace.CurrentSolution
            .AddProjectReference(startup, new ProjectReference(client))
            .AddProjectReference(startup, new ProjectReference(services))
            .AddProjectReference(client, new ProjectReference(contracts));
        File.WriteAllText(Profile, """
            {
              "projects": {
                "Host.csproj": "startup",
                "Client.csproj": "presentation",
                "Contracts.csproj": "other",
                "Services.csproj": "application"
              }
            }
            """);

        var count = ArchitectureCheck.Analyze(solution, Profile, _run, CancellationToken.None);

        Assert.Equal(1, count);
        Assert.Empty(_run.Issues);
        Assert.Empty(_run.Findings);
    }

    [Fact]
    public void Analyze_MultipleTargetVariants_PreservesVariantSpecificReferences()
    {
        AddProject("Client(net10.0)", "Client.csproj");
        var windows = AddProject("Client(net10.0-windows)", "Client.csproj");
        var services = AddProject("Services", "Services.csproj");
        var solution = _workspace.CurrentSolution.AddProjectReference(windows, new ProjectReference(services));
        File.WriteAllText(Profile, """
            {"projects":{"Client.csproj":"presentation","Services.csproj":"application"}}
            """);

        var count = ArchitectureCheck.Analyze(solution, Profile, _run, CancellationToken.None);

        Assert.Equal(2, count);
        Assert.Empty(_run.Issues);
        Assert.Equal("Client(net10.0-windows)", Assert.Single(_run.Findings).Project);
    }

    [Theory]
    [InlineData("startup")]
    [InlineData("application")]
    [InlineData("presentation")]
    public void Analyze_OnlyOneRole_RecordsSkippedCheck(string role)
    {
        AddProject("Host", "Host.csproj");
        var solution = _workspace.CurrentSolution;
        File.WriteAllText(Profile, $$$"""{"projects":{"Host.csproj":"{{{role}}}"}}""");

        var count = ArchitectureCheck.Analyze(solution, Profile, _run, CancellationToken.None);

        Assert.Equal(0, count);
        Assert.Empty(_run.Issues);
        Assert.Contains("not checked", Assert.Single(_run.Notes));
        Assert.Empty(_run.Findings);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{"projects":{}}""")]
    [InlineData("""{"projects":{"Client.csproj":"client"}}""")]
    [InlineData("""{"projects":{"Client.csproj":12}}""")]
    [InlineData("""{"projects":{"Client.csproj":"presentation"},"other":{}}""")]
    [InlineData("""{"projects":{"Client.csproj":"presentation","Missing.csproj":"application"}}""")]
    [InlineData("""{"projects":{"Client.csproj":"presentation","Client.csproj":"application"}}""")]
    [InlineData("""{"projects":{"Client.csproj":"presentation","./Client.csproj":"other"}}""")]
    [InlineData("""{"projects":[]}""")]
    public void Analyze_InvalidProfile_ReportsIncompleteCheck(string profile)
    {
        AddProject("Client", "Client.csproj");
        var solution = _workspace.CurrentSolution;
        File.WriteAllText(Profile, profile);

        var count = ArchitectureCheck.Analyze(solution, Profile, _run, CancellationToken.None);

        Assert.Equal(0, count);
        Assert.Contains("ARK-02", Assert.Single(_run.Issues));
        Assert.Empty(_run.Findings);
    }

    [Fact]
    public void Analyze_MissingProfile_RecordsIssue()
    {
        var solution = _workspace.CurrentSolution;

        var count = ArchitectureCheck.Analyze(solution, Profile, _run, CancellationToken.None);

        Assert.Equal(0, count);
        Assert.Contains("ARK-02", Assert.Single(_run.Issues));
    }

    [Fact]
    public void Analyze_Canceled_StopsBeforeLoading()
    {
        var solution = _workspace.CurrentSolution;
        var canceled = new CancellationToken(canceled: true);

        Assert.Throws<OperationCanceledException>(() => ArchitectureCheck.Analyze(solution, Profile, _run, canceled));
        Assert.Empty(_run.Inputs);
    }

    public void Dispose()
    {
        _workspace.Dispose();
        _folder.Delete(recursive: true);
    }

    private ProjectId AddProject(string name, string relative)
    {
        var id = ProjectId.CreateNewId();
        var path = Path.GetFullPath(relative, _folder.FullName);
        var info = Microsoft.CodeAnalysis.ProjectInfo.Create(
            id,
            VersionStamp.Create(),
            name,
            name,
            LanguageNames.CSharp,
            filePath: path);
        _workspace.AddProject(info);

        return id;
    }
}
