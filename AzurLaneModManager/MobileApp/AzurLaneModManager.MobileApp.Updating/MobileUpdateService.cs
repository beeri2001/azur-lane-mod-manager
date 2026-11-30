using System.Net.Http.Json;
using System.Text.Json;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Requests.Versions;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.Settings;

namespace AzurLaneModManager.MobileApp.Updating;

/// <summary>
/// The Android app's update, in the steps the user follows: <see cref="PrepareAsync"/> downloads and checks the APK, and <see cref="TryStartInstallAsync"/> hands it to
///  Android's installer.
/// Android stops the app for the install and does not report back, so at the next start <see cref="TakeFinishedUpdate"/> tells whether the update went through.
/// </summary>
public sealed class MobileUpdateService
{
    /// <summary>
    /// The name of the <see cref="HttpClient"/> the requests to the mod server are sent with (the APK itself with <see cref="ApkDownloader.HttpClientName"/>).
    /// </summary>
    public const string HttpClientName = nameof(MobileUpdateService);

    private const string ApkExtension = ".apk";
    private const int DigestLength = 64;

    private static readonly IReadOnlyDictionary<ApkDownloadResult, MobileUpdatePreparationOutcome> OutcomesByDownloadResult = new Dictionary<ApkDownloadResult, MobileUpdatePreparationOutcome>
    {
        [ApkDownloadResult.Downloaded] = MobileUpdatePreparationOutcome.Ready,
        [ApkDownloadResult.NotTheListedFile] = MobileUpdatePreparationOutcome.ApkNotTheListedFile,
        [ApkDownloadResult.NotOffered] = MobileUpdatePreparationOutcome.ApkNotOffered,
        [ApkDownloadResult.NotReady] = MobileUpdatePreparationOutcome.ApkNotReady,
        [ApkDownloadResult.ModServerFailed] = MobileUpdatePreparationOutcome.ModServerFailed
    };

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ApkDownloader _downloader;
    private readonly AppBuild _appBuild;
    private readonly IApkSignatureChecker _signatureChecker;
    private readonly IApkInstaller _installer;
    private readonly ISettingsStore _settingsStore;
    private readonly string _updateDirectory;
    private readonly JsonSerializerOptions _jsonOptions = ApiJson.CreateOptions();

    // Held while the update directory is written.
    private readonly SemaphoreSlim _updateDirectoryGate = new SemaphoreSlim(1, 1);

    // The preparation whose APK the update directory holds now.
    private MobileUpdatePreparation? _readyPreparation;

    /// <param name="httpClientFactory">Creates the clients that send the requests to the mod server (<see cref="HttpClientName"/> and <see cref="ApkDownloader.HttpClientName"/>).</param>
    /// <param name="appBuild">The build this app is.</param>
    /// <param name="signatureChecker">Compares the APK's signing key with this app's.</param>
    /// <param name="installer">Hands the APK to Android's installer.</param>
    /// <param name="settingsStore">Keeps the version being updated to until the next start.</param>
    /// <param name="updateDirectory">The directory the APK is downloaded to.</param>
    public MobileUpdateService(
        IHttpClientFactory httpClientFactory,
        AppBuild appBuild,
        IApkSignatureChecker signatureChecker,
        IApkInstaller installer,
        ISettingsStore settingsStore,
        string updateDirectory)
    {
        _httpClientFactory = httpClientFactory;
        _appBuild = appBuild;
        _signatureChecker = signatureChecker;
        _installer = installer;
        _settingsStore = settingsStore;
        _updateDirectory = updateDirectory;

        _downloader = new ApkDownloader(httpClientFactory);
    }

    /// <summary>
    /// Downloads the latest release's APK from <paramref name="api"/> and checks it, continuing a download that was cut off.
    /// Only one preparation runs at a time.
    /// </summary>
    /// <param name="api">The mod server to download from.</param>
    /// <param name="progress">Receives each whole percentage of the download.</param>
    /// <param name="cancellationToken">Stops the download.</param>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public async Task<MobileUpdatePreparation> PrepareAsync(DiscoveredApi api, IProgress<int>? progress, CancellationToken cancellationToken)
    {
        if (!_updateDirectoryGate.Wait(0))
            return CreateStopped(MobileUpdatePreparationOutcome.AlreadyPreparing);

        try
        {
            _readyPreparation = null;
            MobileUpdatePreparation preparation = await PrepareFromModServerAsync(api, progress, cancellationToken);
            if (preparation.Outcome == MobileUpdatePreparationOutcome.Ready)
                _readyPreparation = preparation;

            return preparation;
        }
        finally
        {
            _updateDirectoryGate.Release();
        }
    }

    /// <summary>
    /// Notes the version of <paramref name="preparation"/> for the next start and hands its APK to Android's installer.
    /// Only the latest preparation that ended ready can start.
    /// </summary>
    /// <returns>Whether Android took the APK.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public async Task<bool> TryStartInstallAsync(MobileUpdatePreparation preparation, CancellationToken cancellationToken)
    {
        if (preparation.ApkPath is null || preparation.TargetCommit is null)
            return false;

        if (!_updateDirectoryGate.Wait(0))
            return false;

        try
        {
            return ReferenceEquals(preparation, _readyPreparation) && await StartInstallAsync(preparation.ApkPath, preparation.TargetCommit, cancellationToken);
        }
        finally
        {
            _updateDirectoryGate.Release();
        }
    }

    /// <summary>
    /// The install did not go through while the app kept running, so the next start has no update to report.
    /// The APK stays, so trying again does not download it again.
    /// </summary>
    public void NoteInstallStopped() =>
        _settingsStore.Remove(Setting.UpdatingToCommit);

    /// <summary>
    /// Deletes the APK of an update the user stopped, which can then no longer be installed.
    /// A preparation that is running is left alone.
    /// </summary>
    public void DiscardPreparation()
    {
        if (!_updateDirectoryGate.Wait(0))
            return;

        try
        {
            _readyPreparation = null;
            DeleteApks(keptPath: null);
        }
        finally
        {
            _updateDirectoryGate.Release();
        }
    }

    /// <summary>
    /// How the update started before this start ended, once; its APK is deleted then.
    /// Android does not report the install to the app it replaces, so this build is compared with the version the update went to.
    /// An install Android still holds has not ended: the app can have been stopped while the user was asked to confirm.
    /// </summary>
    public FinishedMobileUpdate TakeFinishedUpdate()
    {
        string? targetCommit = _settingsStore.Read(Setting.UpdatingToCommit);
        if (targetCommit is null)
            return FinishedMobileUpdate.None;

        bool isOnTargetVersion = targetCommit == _appBuild.Commit;
        if (!isOnTargetVersion && _installer.HasOpenInstall)
            return FinishedMobileUpdate.None;

        _settingsStore.Remove(Setting.UpdatingToCommit);
        DeleteApks(keptPath: null);

        return isOnTargetVersion ? FinishedMobileUpdate.Updated : FinishedMobileUpdate.Failed;
    }

    // The note is written first: Android can stop the app as soon as it has the APK.
    private async Task<bool> StartInstallAsync(string apkPath, string targetCommit, CancellationToken cancellationToken)
    {
        _settingsStore.Write(Setting.UpdatingToCommit, targetCommit);

        bool isStarted = false;
        try
        {
            isStarted = await _installer.TryStartInstallAsync(apkPath, cancellationToken);

            return isStarted;
        }
        finally
        {
            if (!isStarted)
                _settingsStore.Remove(Setting.UpdatingToCommit);
        }
    }

    private async Task<MobileUpdatePreparation> PrepareFromModServerAsync(DiscoveredApi api, IProgress<int>? progress, CancellationToken cancellationToken)
    {
        LatestVersion? latest = await AskLatestVersionAsync(api, cancellationToken);
        if (latest is null)
            return CreateStopped(MobileUpdatePreparationOutcome.ModServerFailed);

        if (latest.Lookup != ReleaseLookup.Found || latest.Release is null || latest.AskedBuild != BuildFreshness.Outdated)
            return CreateStopped(MobileUpdatePreparationOutcome.NoNewerRelease);

        if (!latest.Files.TryGetValue(ReleaseFileKinds.AndroidArm64AndX64, out ReleaseFileStatus? listedFile) || !IsDigest(listedFile.Sha256))
            return CreateStopped(MobileUpdatePreparationOutcome.ApkNotOffered);

        string apkPath = Path.Combine(_updateDirectory, listedFile.Sha256 + ApkExtension);
        MobileUpdatePreparationOutcome outcome = await DownloadAndCheckAsync(api, listedFile, apkPath, progress, cancellationToken);

        return outcome == MobileUpdatePreparationOutcome.Ready
            ? new MobileUpdatePreparation(outcome, apkPath, latest.Release.Commit)
            : CreateStopped(outcome);
    }

    // Null when the mod server gave no usable answer.
    private async Task<LatestVersion?> AskLatestVersionAsync(DiscoveredApi api, CancellationToken cancellationToken)
    {
        try
        {
            using HttpRequestMessage request = new GetLatestVersionRequest(_appBuild.Commit).ToHttpRequest(api.BaseUri);
            using HttpResponseMessage response = await _httpClientFactory.CreateClient(HttpClientName).SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<LatestVersion>(_jsonOptions, cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or NotSupportedException or IOException
                                              || exception is OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    private async Task<MobileUpdatePreparationOutcome> DownloadAndCheckAsync(
        DiscoveredApi api,
        ReleaseFileStatus listedFile,
        string apkPath,
        IProgress<int>? progress,
        CancellationToken cancellationToken)
    {
        try
        {
            Directory.CreateDirectory(_updateDirectory);
            DeleteApks(apkPath);

            ApkDownloadResult result = await _downloader.DownloadAsync(api, listedFile, apkPath, progress, cancellationToken);
            if (result != ApkDownloadResult.Downloaded)
                return OutcomesByDownloadResult[result];

            // Android reads the whole APK to check its signature.
            if (await Task.Run(() => _signatureChecker.IsSignedLikeThisApp(apkPath), cancellationToken))
                return MobileUpdatePreparationOutcome.Ready;

            File.Delete(apkPath);

            return MobileUpdatePreparationOutcome.SignedWithAnotherKey;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return MobileUpdatePreparationOutcome.CouldNotWrite;
        }
    }

    // The digest names the file, so only a real digest may: anything else could point outside the update directory.
    private static bool IsDigest(string value) =>
        value.Length == DigestLength && value.All(char.IsAsciiHexDigitLower);

    private static MobileUpdatePreparation CreateStopped(MobileUpdatePreparationOutcome outcome) =>
        new MobileUpdatePreparation(outcome, null, null);

    // An APK that stays behind is deleted by the next update.
    private void DeleteApks(string? keptPath)
    {
        if (!Directory.Exists(_updateDirectory))
            return;

        foreach (string path in Directory.EnumerateFiles(_updateDirectory))
        {
            if (path != keptPath)
                TryDelete(path);
        }
    }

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
