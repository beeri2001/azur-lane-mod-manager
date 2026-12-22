using AzurLaneModManager.Api.Updates;
using AzurLaneModManager.ApiContract.Updates;

namespace AzurLaneModManager.Api.Server;

/// <summary>
/// Finds the file the server can update itself from: that of its program's kind (<see cref="ServerHost.UpdateFileKind"/>), of a release newer than its own build, once
///  it is downloaded; and starts that download when it is asked to.
/// </summary>
public sealed class ServerUpdateFinder
{
    private readonly ServerHost _host;
    private readonly LatestVersionService _latestVersionService;
    private readonly ReleaseFileService _releaseFileService;

    public ServerUpdateFinder(ServerHost host, LatestVersionService latestVersionService, ReleaseFileService releaseFileService)
    {
        _host = host;
        _latestVersionService = latestVersionService;
        _releaseFileService = releaseFileService;
    }

    /// <summary>
    /// The newer release's file, or null when the latest release is not newer, its file is not ready, or the program cannot update itself.
    /// </summary>
    public async Task<ReadyReleaseFile?> FindAsync(CancellationToken cancellationToken)
    {
        if (!_host.CanUpdateItself || !await IsOutdatedAsync(cancellationToken))
            return null;

        return _releaseFileService.FindReadyFile(_host.UpdateFileKind);
    }

    /// <summary>
    /// Starts downloading the newer release's file, also when its last download failed, unless it is ready or downloading already.
    /// Nothing happens when the latest release is not newer, or the program cannot update itself.
    /// </summary>
    public async Task StartDownloadAsync(CancellationToken cancellationToken)
    {
        if (_host.CanUpdateItself && await IsOutdatedAsync(cancellationToken))
            _releaseFileService.StartDownload(_host.UpdateFileKind);
    }

    // The latest version also offers the release's files, so the file is known after a restart too.
    private async Task<bool> IsOutdatedAsync(CancellationToken cancellationToken)
    {
        LatestVersion latestVersion = await _latestVersionService.GetAsync(askedCommit: null, cancellationToken);

        return latestVersion.ApiBuild == BuildFreshness.Outdated;
    }
}
