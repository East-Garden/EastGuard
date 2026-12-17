using NuGet.Versioning;

namespace EastGuard.Cli.Updates;

internal sealed record CliRelease(NuGetVersion Version, string FileName, string Digest)
{
    public bool IsNewerThan(NuGetVersion current)
    {
        return VersionComparer.VersionRelease.Compare(Version, current) > 0;
    }
}
