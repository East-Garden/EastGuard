using EastGuard.Naming.Roslyn;

namespace EastGuard.Naming.Tests.Roslyn;

public sealed class ComparisonTests
{
    [Theory]
    [InlineData("test", 144, 3, 37, 1, 18, 14, 23, 18)]
    [InlineData("fresh", 564, 13, 30, 12, 84, 39, 32, 43)]
    public async Task SelectedChangesKeepCorrectPrimaryReviews(string split, int scored, int ambiguous,
        int originalHits, int originalFalse, int gained, int contradictions, int writes, int vague)
    {
        var path = Directory.CreateTempSubdirectory("naming-comparison-").FullName;

        try
        {
            var suite = Suite.Load(path, split, prepare: true);
            var expected = split == "fresh"
                ? "0f024e51054fef64581fa4465f307bc44dde307bd8fe6728b0317e8caa11f9a0"
                : "96cd2dae85eeb505439591ce60491ed6b4410e9bc7520b768975c41f7d4596d7";
            Assert.Equal(expected, suite.Digest);
            var settings = Settings.Parse(["evaluate", path, "--split", split, "--compiler-only"]);
            var before = (await Experiment.RunAsync(settings, default)).Evaluation!;
            var after = (await Experiment.RunAsync(Settings.Parse(["evaluate", path, "--split", split,
                "--provider", "roslyn-next", "--compiler-only"]), default)).Evaluation!;
            Assert.Equal(scored, after.Labeled);
            Assert.Equal(ambiguous, after.Ambiguous);
            Assert.Equal(0, after.EvidenceMismatches);
            Assert.Equal(before.Cases.Select(c => (c.Id, c.Predicted)), after.Cases.Select(c => (c.Id, c.Roslyn)));
            Assert.Equal(originalHits, before.Results["overall"].Tp);
            Assert.Equal(originalFalse, before.Results["overall"].Fp);
            Assert.Equal(gained, after.Results["overall"].AddedTrue);
            Assert.Equal(originalFalse, after.Results["overall"].RemovedFalse);
            Assert.Equal(contradictions, after.Results["EXP-NAM-001"].Tp);
            Assert.Equal(writes, after.Results["EXP-NAM-002"].Tp);
            Assert.Equal(vague, after.Results["EXP-NAM-003"].Tp);
            Assert.All(after.Results.Values, result =>
            {
                Assert.Equal(0, result.LostTrue);
                Assert.Equal(0, result.AddedFalse);
            });
        }
        finally
        {
            Directory.Delete(path, recursive: true);
        }
    }

    [Fact]
    public void RestrictUnsupportedPatternsToExplicitEvaluation()
    {
        const Change experimental = Change.Preview | Change.Sets | Change.Aggregate | Change.Sign;
        Assert.Equal(Change.All & ~experimental, Refinement.Enabled);
        var settings = Settings.Parse(["analyze", "Demo.csproj", "--provider", "roslyn-next"]);
        Assert.Equal(Refinement.Enabled, settings.Changes);
        Assert.Equal(Change.None, Settings.Parse(["analyze", "Demo.csproj"]).Changes);
    }
}
