using EastGuard.Cli.Catalog;

namespace EastGuard.Tests;

public sealed class CatalogTests
{
    [Fact]
    public void Current_VersionOne_HasEveryIdOnceAndUniqueChecks()
    {
        var catalog = RuleCatalog.Current;

        var ids = catalog.Groups
            .SelectMany(g => g.Ids)
            .ToList();
        var checks = catalog.Active
            .SelectMany(g => g.Checks)
            .Select(c => c.Id)
            .ToList();

        Assert.Equal("1.0", catalog.Standard);
        Assert.Equal(264, catalog.Groups.Length);
        Assert.Equal(271, ids.Count);
        Assert.Distinct(ids);
        Assert.Equal(158, checks.Count);
        Assert.Equal(3, catalog.Experimental.Length);
        var extra = catalog.Experimental
            .SelectMany(g => g.Checks)
            .Select(c => c.Id);
        Assert.Distinct(checks.Concat(extra));
        Assert.All(catalog.Experimental, group =>
        {
            Assert.Equal("experimental", group.Status);
            Assert.Equal("semantic", group.Scope);
            Assert.True(group.ReviewOnly);
        });
    }

    [Fact]
    public void GetRule_ActiveCheck_ResolvesToTestedGroupWithoutAutomaticFix()
    {
        var catalog = RuleCatalog.Current;

        foreach (var group in catalog.Active.Concat(catalog.Experimental))
        {
            Assert.NotEmpty(group.Ids);

            foreach (var id in group.Ids)
            {
                Assert.Same(group, catalog.GetRule(id));
            }

            Assert.NotNull(group.Action);
            Assert.False(group.CanFix);
            Assert.Equal("xUnit", group.Tests);

            foreach (var check in group.Checks)
            {
                Assert.Same(group, catalog.GetRule(check.Id));
            }
        }
    }
}
