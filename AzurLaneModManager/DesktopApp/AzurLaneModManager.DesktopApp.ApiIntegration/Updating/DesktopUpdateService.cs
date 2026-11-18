using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Requests.Server;
using AzurLaneModManager.ApiContract.Requests.Versions;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.Releases;
using AzurLaneModManager.Settings;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Updating;

/// <summary>
/// The desktop app's update, in the steps the user follows: <see cref="PrepareAsync"/> downloads the release zip from the mod server and unpacks the desktop app's part,
///  <see cref="AskModServerToUpdateAsync"/> has the mod server update itself, and <see cref="TryStartUpdate"/> starts the new launcher, after which the app ends.
/// At the next start, <see cref="TakeFinishedUpdate"/> tells whether the update went through.
/// </summary>
public sealed class DesktopUpdateService
{
    private const string ZipFileName = "release.zip";

    // The zip, and its unpacked part: the whole release is compressed to about half, and the desktop app is only a part of it.
    private const int NeededRoomPerZipByte = 3;

    private static readonly IReadOnlyDictionary<ReleaseUnpackResult, DesktopUpdatePreparationOutcome> OutcomesByUnpackResult = new Dictionary<ReleaseUnpackResult, DesktopUpdatePreparationOutcome>
    {
        [ReleaseUnpackResult.Unpacked] = DesktopUpdatePreparationOutcome.Ready,
        [ReleaseUnpackResult.PartMissing] = DesktopUpdatePreparationOutcome.ZipRefused,
        [ReleaseUnpackResult.EntryOutsideDirectory] = DesktopUpdatePreparationOutcome.ZipRefused,
        [ReleaseUnpackResult.TooLarge] = DesktopUpdatePreparationOutcome.ZipRefused,
        [ReleaseUnpackResult.Damaged] = DesktopUpdatePreparationOutcome.ZipRefused,
        [ReleaseUnpackResult.SwapNotFinished] = DesktopUpdatePreparationOutcome.SwapNotFinished
    };

    private readonly ApiRequestSender _sender;
    private readonly ReleaseZipDownloader _downloader;
    private readonly AppBuild _appBuild;
    private readonly ReleaseZipUnpacker _unpacker;
    private readonly IFreeSpaceReader _freeSpaceReader;
    private readonly IDesktopUpdateLauncher _launcher;
    private readonly ISettingsStore _settingsStore;
    private readonly string? _releaseDirectory;
    private readonly JsonSerializerOptions _jsonOptions = ApiJson.CreateOptions();

    // Held while the update directory is written, and from the launcher's start on: the launcher swaps in whatever that directory holds.
    private readonly SemaphoreSlim _updateDirectoryGate = new SemaphoreSlim(1, 1);

    // The preparation whose files the update directory holds now.
    private DesktopUpdatePreparation? _unpackedPreparation;

    /// <summary>
    /// Whether this program runs from a release, so a launcher can update it.
    /// </summary>
    public bool CanUpdate => _releaseDirectory is not null;

    /// <param name="sender">Sends the requests to the mod server.</param>
    /// <param name="downloader">Downloads the release zip.</param>
    /// <param name="appBuild">The build this program is.</param>
    /// <param name="unpacker">Unpacks the desktop app's part of the zip.</param>
    /// <param name="freeSpaceReader">Reads the room left on the release's disk.</param>
    /// <param name="launcher">Starts the new launcher.</param>
    /// <param name="settingsStore">Keeps the version being updated to until the next start.</param>
    /// <param name="releaseDirectory">The release this program runs from; null for a build from the source code.</param>
    public DesktopUpdateService(
        ApiRequestSender sender,
        ReleaseZipDownloader downloader,
        AppBuild appBuild,
        ReleaseZipUnpacker unpacker,
        IFreeSpaceReader freeSpaceReader,
        IDesktopUpdateLauncher launcher,
        ISettingsStore settingsStore,
        string? releaseDirectory)
    {
        _sender = sender;
        _downloader = downloader;
        _appBuild = appBuild;
        _unpacker = unpacker;
        _freeSpaceReader = freeSpaceReader;
        _launcher = launcher;
        _settingsStore = settingsStore;
        _releaseDirectory = releaseDirectory;
    }

    /// <summary>
    /// Downloads the latest release's zip from <paramref name="api"/>, checks it, and unpacks the desktop app's part into its update directory.
    /// Only one preparation runs at a time, and none once the update has started; the zip itself is deleted afterwards.
    /// A new preparation replaces the files of the one before it, which can then no longer be started.
    /// </summary>
    /// <param name="api">The mod server to download from.</param>
    /// <param name="progress">Receives each whole percentage of the download.</param>
    /// <param name="cancellationToken">Stops the download.</param>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public async Task<DesktopUpdatePreparation> PrepareAsync(DiscoveredApi api, IProgress<int>? progress, CancellationToken cancellationToken)
    {
        if (_releaseDirectory is null)
            return new DesktopUpdatePreparation(DesktopUpdatePreparationOutcome.NotInRelease, null, false);

        if (!_updateDirectoryGate.Wait(0))
            return new DesktopUpdatePreparation(DesktopUpdatePreparationOutcome.AlreadyPreparing, null, false);

        try
        {
            _unpackedPreparation = null;
            DesktopUpdatePreparation preparation = await PrepareFromReleaseAsync(api, _releaseDirectory, progress, cancellationToken);
            if (preparation.Outcome == DesktopUpdatePreparationOutcome.Ready)
                _unpackedPreparation = preparation;

            return preparation;
        }
        finally
        {
            _updateDirectoryGate.Release();
        }
    }

    /// <summary>
    /// Asks <paramref name="api"/> to update itself to the latest release.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public async Task<ModServerUpdateAnswer> AskModServerToUpdateAsync(DiscoveredApi api, CancellationToken cancellationToken)
    {
        try
        {
            using HttpResponseMessage response = await _sender.SendAsync(api, new UpdateServerRequest(), cancellationToken);

            return response.StatusCode == HttpStatusCode.Accepted ? ModServerUpdateAnswer.Updating : ModServerUpdateAnswer.Failed;
        }
        catch (ModServerRefusedException exception) when (exception.Refusal == ModServerRefusal.Conflict)
        {
            return ModServerUpdateAnswer.NoNewerZip;
        }
        catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.NotImplemented)
        {
            return ModServerUpdateAnswer.CannotUpdateItself;
        }
        catch (Exception exception) when (exception is HttpRequestException or ModServerRefusedException || exception is OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return ModServerUpdateAnswer.Failed;
        }
    }

    /// <summary>
    /// Notes the version of <paramref name="preparation"/> for the next start and starts its unpacked launcher, which waits for this program to end.
    /// Only the latest preparation that ended ready can start, and only once: the update directory stays untouched from then on.
    /// </summary>
    /// <returns>Whether the launcher was started; the app ends only then.</returns>
    public bool TryStartUpdate(DesktopUpdatePreparation preparation)
    {
        if (_releaseDirectory is null || preparation.TargetCommit is null)
            return false;

        if (!_updateDirectoryGate.Wait(0))
            return false;

        bool isStarted = false;
        try
        {
            if (ReferenceEquals(preparation, _unpackedPreparation))
            {
                _settingsStore.Write(Setting.UpdatingToCommit, preparation.TargetCommit);
                isStarted = _launcher.TryStart(_releaseDirectory);
                if (!isStarted)
                    _settingsStore.Remove(Setting.UpdatingToCommit);
            }

            return isStarted;
        }
        finally
        {
            if (!isStarted)
                _updateDirectoryGate.Release();
        }
    }

    /// <summary>
    /// Deletes the prepared update the user declined, which can then no longer be started.
    /// A preparation that is running and an update that has started are left alone, as is a swap that was cut off.
    /// </summary>
    public void DiscardPreparation()
    {
        if (_releaseDirectory is null || !_updateDirectoryGate.Wait(0))
            return;

        try
        {
            _unpackedPreparation = null;
            _unpacker.Discard(_releaseDirectory, LaunchedProgram.DesktopApp);
        }
        finally
        {
            _updateDirectoryGate.Release();
        }
    }

    /// <summary>
    /// How the update started before this start ended, once: the launcher sends no message, so this build is compared with the version the update went to.
    /// </summary>
    public FinishedDesktopUpdate TakeFinishedUpdate()
    {
        string? targetCommit = _settingsStore.Read(Setting.UpdatingToCommit);
        if (targetCommit is null)
            return FinishedDesktopUpdate.None;

        _settingsStore.Remove(Setting.UpdatingToCommit);

        return targetCommit == _appBuild.Commit ? FinishedDesktopUpdate.Updated : FinishedDesktopUpdate.Failed;
    }

    private async Task<DesktopUpdatePreparation> PrepareFromReleaseAsync(DiscoveredApi api, string releaseDirectory, IProgress<int>? progress, CancellationToken cancellationToken)
    {
        LatestVersion? latest = await AskLatestVersionAsync(api, cancellationToken);
        if (latest is null)
            return new DesktopUpdatePreparation(DesktopUpdatePreparationOutcome.ModServerFailed, null, false);

        bool isModServerOutdated = latest.ApiBuild == BuildFreshness.Outdated;
        bool isModServerUpToDate = latest.ApiBuild == BuildFreshness.UpToDate;
        if (latest.Lookup != ReleaseLookup.Found || latest.Release is null || latest.AskedBuild != BuildFreshness.Outdated)
            return new DesktopUpdatePreparation(DesktopUpdatePreparationOutcome.NoNewerRelease, null, isModServerOutdated, isModServerUpToDate);

        DesktopUpdatePreparationOutcome outcome = await DownloadAndUnpackAsync(api, latest, releaseDirectory, progress, cancellationToken);

        return new DesktopUpdatePreparation(outcome, outcome == DesktopUpdatePreparationOutcome.Ready ? latest.Release.Commit : null, isModServerOutdated, isModServerUpToDate);
    }

    // Null when the mod server gave no usable answer.
    private async Task<LatestVersion?> AskLatestVersionAsync(DiscoveredApi api, CancellationToken cancellationToken)
    {
        try
        {
            using HttpResponseMessage response = await _sender.SendAsync(api, new GetLatestVersionRequest(_appBuild.Commit), cancellationToken);

            return await response.Content.ReadFromJsonAsync<LatestVersion>(_jsonOptions, cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or ModServerRefusedException or JsonException or NotSupportedException or IOException
                                              || exception is OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    // The state the mod server lists is not asked for: requesting the zip is what makes a mod server that does not download by itself start.
    private async Task<DesktopUpdatePreparationOutcome> DownloadAndUnpackAsync(
        DiscoveredApi api,
        LatestVersion latest,
        string releaseDirectory,
        IProgress<int>? progress,
        CancellationToken cancellationToken)
    {
        if (!latest.Files.TryGetValue(ReleaseFileKinds.DesktopAndApiWindowsX64, out ReleaseFileStatus? listedFile))
            return DesktopUpdatePreparationOutcome.ZipNotOffered;

        string updateDirectory = Path.Combine(releaseDirectory, ReleaseLayout.UpdateDirectoryName);
        string zipPath = Path.Combine(updateDirectory, ZipFileName);

        // A zip an earlier run could not delete does not count against the room.
        TryDelete(zipPath);
        if (_freeSpaceReader.ReadFreeBytes(releaseDirectory) is long freeBytes && freeBytes < listedFile.Size * NeededRoomPerZipByte)
            return DesktopUpdatePreparationOutcome.NoRoom;

        try
        {
            Directory.CreateDirectory(updateDirectory);
            DesktopUpdatePreparationOutcome? downloadFailure = await DownloadAsync(api, listedFile, zipPath, progress, cancellationToken);
            if (downloadFailure is DesktopUpdatePreparationOutcome failure)
                return failure;

            ReleaseUnpackResult result = await Task.Run(() => _unpacker.Unpack(zipPath, releaseDirectory, LaunchedProgram.DesktopApp), cancellationToken);

            return OutcomesByUnpackResult[result];
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return DesktopUpdatePreparationOutcome.CouldNotWrite;
        }
        finally
        {
            TryDelete(zipPath);
        }
    }

    // Null when the zip arrived and is the listed file.
    private async Task<DesktopUpdatePreparationOutcome?> DownloadAsync(
        DiscoveredApi api,
        ReleaseFileStatus listedFile,
        string zipPath,
        IProgress<int>? progress,
        CancellationToken cancellationToken)
    {
        try
        {
            bool isListedFile = await _downloader.DownloadAsync(api, listedFile, zipPath, progress, cancellationToken);

            return isListedFile ? null : DesktopUpdatePreparationOutcome.ZipNotTheListedFile;
        }
        catch (ModServerRefusedException)
        {
            return DesktopUpdatePreparationOutcome.ZipNotOffered;
        }
        catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.ServiceUnavailable)
        {
            return DesktopUpdatePreparationOutcome.ZipNotReady;
        }
        catch (Exception exception) when (exception is HttpRequestException || exception is OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return DesktopUpdatePreparationOutcome.ModServerFailed;
        }
    }

    // A zip that stays behind is deleted by the next update.
    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }
}
