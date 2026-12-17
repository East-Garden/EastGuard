namespace EastGuard.Cli.Updates;

internal interface IReleaseClient
{
    /// <exception cref="InvalidDataException">The release or asset metadata is invalid.</exception>
    Task<CliRelease> GetLatestAsync(CancellationToken cancellationToken);

    /// <exception cref="InvalidDataException">The download differs from the release digest.</exception>
    Task DownloadAsync(CliRelease release, string destination, CancellationToken cancellationToken);
}
