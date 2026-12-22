using AzurLaneModManager.Api.Updates;
using AzurLaneModManager.Releases;

namespace AzurLaneModManager.Api.Server;

/// <summary>
/// Follows the update requests of a mod server on its own (<see cref="StandaloneRelease"/>), as the tray program does for its own.
/// It unpacks the new version while the server runs on, and only then asks the server to end, so the start script can swap it in.
/// </summary>
public sealed class StandaloneServerUpdater
{
    private readonly ServerUpdateService _updates;
    private readonly ServerEndingService _endings;
    private readonly ReleaseUnpacker _unpacker;
    private readonly string _releaseDirectory;
    private readonly ILogger<StandaloneServerUpdater> _logger;

    public StandaloneServerUpdater(
        ServerUpdateService updates,
        ServerEndingService endings,
        ReleaseUnpacker unpacker,
        string releaseDirectory,
        ILogger<StandaloneServerUpdater> logger)
    {
        _updates = updates;
        _endings = endings;
        _unpacker = unpacker;
        _releaseDirectory = releaseDirectory;
        _logger = logger;
    }

    /// <summary>
    /// Follows requests until an update is unpacked, or the server is released.
    /// An update that could not be unpacked leaves the server running, and a later request tries again.
    /// </summary>
    /// <returns>Whether an update is unpacked, also when the server was asked to end in another way in the meantime.</returns>
    public async Task<bool> FollowRequestsAsync()
    {
        while (true)
        {
            ReadyReleaseFile releaseFile;
            try
            {
                releaseFile = await _updates.Requested;
            }
            catch (OperationCanceledException)
            {
                // The server was released without such a request (restarted or stopped).
                return false;
            }

            if (TryUnpack(releaseFile))
            {
                _endings.Request(ServerEnding.Update);
                return true;
            }

            _updates.AllowAnotherRequest();
        }
    }

    private bool TryUnpack(ReadyReleaseFile releaseFile)
    {
        try
        {
            ReleaseUnpackResult result = _unpacker.Unpack(releaseFile.Path, _releaseDirectory, LaunchedProgram.LinuxModServer);
            if (result == ReleaseUnpackResult.Unpacked)
            {
                _logger.LogInformation("{Name} is unpacked; the mod server ends, and its start script starts the new version.", releaseFile.File.Name);
                return true;
            }

            _logger.LogError("The mod server was not updated: {Name} could not be unpacked ({Result}).", releaseFile.File.Name, result);
        }
        catch (Exception exception)
        {
            // Every kind: nothing else would tell of it, and later requests would no longer be followed.
            _logger.LogError(exception, "The mod server was not updated: {Name} could not be unpacked into {ReleaseDirectory}.", releaseFile.File.Name, _releaseDirectory);
        }

        return false;
    }
}
