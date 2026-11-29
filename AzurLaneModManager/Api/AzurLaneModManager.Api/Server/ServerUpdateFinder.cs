using AzurLaneModManager.Api.Updates;
using AzurLaneModManager.ApiContract.Updates;

namespace AzurLaneModManager.Api.Server;

/// <summary>
/// Finds the zip the server can update itself from: that of a release newer than its own build, once it is downloaded.
/// </summary>
public sealed class ServerUpdateFinder
{
    private readonly LatestVersionService _latestVersionService;
    private readonly ReleaseFileService _releaseFileService;

    public ServerUpdateFinder(LatestVersionService latestVersionService, ReleaseFileService releaseFileService)
    {
        _latestVersionService = latestVersionService;
        _releaseFileService = releaseFileService;
    }

    /// <summary>
    /// The newer release's zip, or null when the latest release is not newer or its zip is not ready.
    /// </summary>
    public async Task<ReadyReleaseFile?> FindAsync(CancellationToken cancellationToken)
    {
        // The latest version also offers the release's files, so the zip is known after a restart too.
        LatestVersion latestVersion = await _latestVersionService.GetAsync(askedCommit: null, cancellationToken);

        return latestVersion.ApiBuild == BuildFreshness.Outdated ? _releaseFileService.FindReadyFile(ReleaseFileKinds.DesktopAndApiWindowsX64) : null;
    }
}
