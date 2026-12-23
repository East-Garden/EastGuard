using EastGuard.Cli;
using EastGuard.Cli.Runs;

namespace EastGuard.Tests;

public sealed class ReadabilityTests
{
    [Fact]
    public void Calculate_SharedFileAndRepeatedFindings_CountsEachCheckedRuleOncePerPath()
    {
        var run = new AnalysisRun
        {
            Target = "Demo.slnx",
            Scope = "workspace",
            Files =
            [
                new("Shared.cs", "First", "", false, ["FL-02", "FMT-07", "EXP-NAM-001"], []),
                new("Shared.cs", "Second", "", false, ["FL-02", "STR-03"], []),
                new("Clean.cs", "First", "", false, ["FMT-07"], []),
                new("Card.razor", "First", "", false, ["BLZ-01"], []),
                new("Auto.cs", "First", "", true, [], []),
                new("Migration.cs", "First", "", false, [], [], ExcludedMigration: true)
            ],
            Findings =
            [
                Violation("Shared.cs", "FL-02"),
                Violation("Shared.cs", "FL-02") with { Project = "Second" },
                Violation("Shared.cs", "FL-02") with { Line = 2 },
                Violation("Shared.cs", "STR-03") with { Kind = "review" }
            ]
        };

        var result = Readability.Calculate(run);

        Assert.Equal(75m, result.Score);
        Assert.Equal(4, result.Checks);
        Assert.Equal(1, result.Failed);
        Assert.Equal(3, result.Files.Length);
        Assert.Equal(new FileReadability("Shared.cs", 66.67m, 3, 1, 3, 1), result.Files[0]);
        Assert.Equal(100m, result.Files[1].Score);
        Assert.Null(result.Files[2].Score);
    }

    [Fact]
    public void Calculate_MultipleRoutesFromOneVariant_FailsOnlyOneApplicationCheck()
    {
        var run = new AnalysisRun
        {
            Target = "Demo.slnx",
            Scope = "workspace",
            PresentationVariants = 2,
            Files = [new("Demo.cs", "Demo", "", false, ["FL-02"], [])],
            Findings =
            [
                Violation("Demo.csproj", "ARK-02"),
                Violation("Demo.csproj", "ARK-02") with { Message = "Another route" }
            ]
        };

        var result = Readability.Calculate(run);

        Assert.Equal(66.67m, result.Score);
        Assert.Equal(100m, Assert.Single(result.Files).Score);
    }

    [Fact]
    public void Calculate_ChangedEngine_WithholdsScores()
    {
        var run = new AnalysisRun
        {
            Target = "Demo.cs",
            Scope = "syntax",
            Engine = "previous",
            Files = [new("Demo.cs", "", "", false, ["FL-02"], [])]
        };

        var result = Readability.Calculate(run);

        Assert.Null(result.Score);
        Assert.Null(Assert.Single(result.Files).Score);
    }

    private static Finding Violation(string file, string rule)
    {
        return new Finding
        {
            File = file,
            Id = rule,
            Rule = rule,
            Kind = "violation",
            Project = "First",
            Line = 1,
            Column = 1,
            Length = 1,
            Message = "Example"
        };
    }
}
