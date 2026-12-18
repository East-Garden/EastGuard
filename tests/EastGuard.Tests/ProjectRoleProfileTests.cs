using System.Text.Json;
using EastGuard.Cli;
using EastGuard.Cli.Runs;
using EastGuard.Cli.Scanning;
using Microsoft.CodeAnalysis;

namespace EastGuard.Tests;

public sealed class ProjectRoleProfileTests : IDisposable
{
    private readonly AdhocWorkspace _workspace = new();
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("EastGuard-");
    private string Target => Path.Combine(_folder.FullName, "Sample.slnx");
    private string DefaultProfile => Target + ".egsettings.json";

    [Theory]
    [InlineData("Yes", true)]
    [InlineData("n", false)]
    [InlineData("", false)]
    public async Task SelectAsync_MissingProfile_OffersCreationAndRequiresConsent(string answer, bool accepted)
    {
        await File.WriteAllTextAsync(Target, "<Solution />");
        using var input = new StringReader(answer);
        using var output = new StringWriter();
        var prompt = new ProfilePrompt(input, output);

        var options = new Options("analyze", Target);

        var profile = await ProjectRoleProfile.SelectAsync(options, prompt, CancellationToken.None);

        Assert.Contains(DefaultProfile, output.ToString());
        Assert.Equal(accepted, profile?.Generate == true);
        Assert.False(File.Exists(DefaultProfile));
    }

    [Theory]
    [InlineData(".egsettings.json")]
    [InlineData(".egsettings")]
    [InlineData(".eastguard.json")]
    public async Task SelectAsync_ExistingDefaultOrExplicitProfile_DoesNotPrompt(string suffix)
    {
        var existingPath = Target + suffix;
        await File.WriteAllTextAsync(existingPath, "{}");
        using var input = new StringReader("y");
        using var output = new StringWriter();
        var prompt = new ProfilePrompt(input, output);
        var options = new Options("analyze", Target);
        var explicitPath = Path.Combine(_folder.FullName, "custom.json");

        var existing = await ProjectRoleProfile.SelectAsync(options, prompt, CancellationToken.None);
        var custom = await ProjectRoleProfile.SelectAsync(
            options with { Profile = explicitPath }, prompt, CancellationToken.None);

        Assert.Equal(new ProjectRoleProfile(existingPath, Generate: false), existing);
        Assert.Equal(new ProjectRoleProfile(explicitPath, Generate: false), custom);
        Assert.Equal("", output.ToString());
    }

    [Fact]
    public async Task SelectAsync_BothSettingsNamesExist_PrefersTheJsonSuffix()
    {
        await File.WriteAllTextAsync(Target + ".egsettings", "{}");
        await File.WriteAllTextAsync(DefaultProfile, "{}");
        var options = new Options("analyze", Target);

        var result = await ProjectRoleProfile.SelectAsync(options, null, CancellationToken.None);

        Assert.Equal(new ProjectRoleProfile(DefaultProfile, Generate: false), result);
    }

    [Fact]
    public async Task SelectAsync_JsonNoninteractiveOrStandaloneAnalysis_DoesNotPrompt()
    {
        await File.WriteAllTextAsync(Target, "<Solution />");
        var source = Path.Combine(_folder.FullName, "Source.cs");
        await File.WriteAllTextAsync(source, "namespace Sample;");
        using var input = new StringReader("y");
        using var output = new StringWriter();
        var prompt = new ProfilePrompt(input, output);
        var options = new Options("analyze", Target);

        var jsonOptions = options with { Json = true };
        var jsonProfile = await ProjectRoleProfile.SelectAsync(jsonOptions, prompt, CancellationToken.None);
        var unattended = await ProjectRoleProfile.SelectAsync(options, null, CancellationToken.None);
        var standalone = options with { Argument = source };
        var fileProfile = await ProjectRoleProfile.SelectAsync(standalone, prompt, CancellationToken.None);

        Assert.Null(jsonProfile);
        Assert.Null(unattended);
        Assert.Null(fileProfile);
        Assert.Equal("", output.ToString());
    }

    [Fact]
    public async Task CreateAsync_LoadedProjects_WritesAProfileUsableByArchitectureCheck()
    {
        var presentation = AddProject("Sample.Presentation.csproj");
        var application = AddProject("Sample.Application.csproj");
        AddProject("Sample.Application.csproj");
        AddProject("Sample.Application.Abstractions.csproj");
        AddProject("Sample.Web.csproj");
        var solution = _workspace.CurrentSolution.AddProjectReference(presentation, new ProjectReference(application));
        var profile = new ProjectRoleProfile(DefaultProfile, Generate: true);
        var run = new AnalysisRun { Target = Target, Scope = "workspace" };

        await profile.CreateAsync(solution, run, CancellationToken.None);
        var count = ArchitectureCheck.Analyze(solution, profile.FilePath, run, CancellationToken.None);

        Assert.Equal(DefaultProfile, run.Profile);
        Assert.Equal(1, count);
        Assert.Equal("ARK-02", Assert.Single(run.Findings).Rule);
        Assert.Empty(run.Issues);
        var profileText = await File.ReadAllTextAsync(DefaultProfile);
        using var json = JsonDocument.Parse(profileText);
        var projects = json.RootElement.GetProperty("projects");
        Assert.Equal(4, projects.GetPropertyCount());
        Assert.Equal("startup", projects.GetProperty("Sample.Web.csproj").GetString());
        Assert.Equal("other", projects.GetProperty("Sample.Application.Abstractions.csproj").GetString());
    }

    [Fact]
    public async Task CreateAsync_WebWithoutSeparatePresentation_UsesPresentationRoleAndPreservesExistingProfile()
    {
        AddProject("Sample.Web.csproj");
        var solution = _workspace.CurrentSolution;
        var profile = new ProjectRoleProfile(DefaultProfile, Generate: true);
        var run = new AnalysisRun { Target = Target, Scope = "workspace" };

        await profile.CreateAsync(solution, run, CancellationToken.None);
        var profileText = await File.ReadAllTextAsync(DefaultProfile);
        using var json = JsonDocument.Parse(profileText);
        var projects = json.RootElement.GetProperty("projects");
        Assert.Equal("presentation", projects.GetProperty("Sample.Web.csproj").GetString());

        const string edited = """{"projects":{"Sample.Web.csproj":"other"}}""";
        await File.WriteAllTextAsync(DefaultProfile, edited);
        await profile.CreateAsync(solution, run, CancellationToken.None);
        var savedText = await File.ReadAllTextAsync(DefaultProfile);
        Assert.Equal(edited, savedText);
    }

    public void Dispose()
    {
        _workspace.Dispose();
        _folder.Delete(recursive: true);
    }

    private ProjectId AddProject(string file)
    {
        var id = ProjectId.CreateNewId();
        var name = Path.GetFileNameWithoutExtension(file);
        var path = Path.Combine(_folder.FullName, file);
        var project = Microsoft.CodeAnalysis.ProjectInfo.Create(
            id, VersionStamp.Create(), name, name, LanguageNames.CSharp, filePath: path);
        _workspace.AddProject(project);

        return id;
    }
}
