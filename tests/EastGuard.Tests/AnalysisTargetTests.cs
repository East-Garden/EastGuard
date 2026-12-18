using EastGuard.Cli;

namespace EastGuard.Tests;

public sealed class AnalysisTargetTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("EastGuard-");

    [Theory]
    [InlineData("Demo.sln")]
    [InlineData("Demo.SLNX")]
    public void Discover_SolutionAlongsideProjects_PrefersSolution(string name)
    {
        var solution = Path.Combine(_folder.FullName, name);
        File.WriteAllText(solution, "");
        var project = Path.Combine(_folder.FullName, "App.csproj");
        File.WriteAllText(project, "");

        var target = AnalysisTarget.Discover(_folder.FullName);

        Assert.Equal(solution, target);
    }

    [Fact]
    public void Discover_OnlyProject_IgnoresNestedSolution()
    {
        var project = Path.Combine(_folder.FullName, "App.CSPROJ");
        File.WriteAllText(project, "");
        var nested = _folder.CreateSubdirectory("nested");
        var solution = Path.Combine(nested.FullName, "Other.sln");
        File.WriteAllText(solution, "");

        var target = AnalysisTarget.Discover(_folder.FullName);

        Assert.Equal(project, target);
    }

    [Theory]
    [InlineData("App.sln", "App.slnx")]
    [InlineData("A.csproj", "B.csproj")]
    public void Discover_AmbiguousTarget_ListsCandidates(string first, string second)
    {
        var firstPath = Path.Combine(_folder.FullName, first);
        var secondPath = Path.Combine(_folder.FullName, second);
        File.WriteAllText(firstPath, "");
        File.WriteAllText(secondPath, "");

        var error = Assert.Throws<ArgumentException>(() => AnalysisTarget.Discover(_folder.FullName));

        Assert.Contains(first, error.Message);
        Assert.Contains(second, error.Message);
    }

    [Fact]
    public void Discover_NoTarget_RequiresExplicitPath()
    {
        var file = Path.Combine(_folder.FullName, "Sample.cs");
        File.WriteAllText(file, "");

        var error = Assert.Throws<ArgumentException>(() => AnalysisTarget.Discover(_folder.FullName));

        Assert.Contains("eastguard analyze <path>", error.Message);
    }

    public void Dispose()
    {
        _folder.Delete(recursive: true);
    }
}
