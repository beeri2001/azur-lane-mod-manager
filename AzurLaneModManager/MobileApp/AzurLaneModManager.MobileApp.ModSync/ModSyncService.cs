using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Requests;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.Databases;
using AzurLaneModManager.Events;
using AzurLaneModManager.MobileApp.ModInstall;
using AzurLaneModManager.ModGroups;
using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Data;
using AzurLaneModManager.Progress.Steps;
using AzurLaneModManager.Progress;
using AzurLaneModManager.Settings;

namespace AzurLaneModManager.MobileApp.ModSync;

public enum ModSyncState
{
    #region Not started

    NotStarted = 10,

    #endregion

    #region Running

    Syncing = 20,

    #endregion

    #region Finished

    Synced = 30,
    Failed = 31

    #endregion
}

/// <summary>
/// Copies the Api's library to the phone: the mods' metadata into the local database, and the preview images and mod files into the app's own storage, so the
///  library can be shown and applied without the Api.
/// One-directional for now (Api to phone).
/// </summary>
public sealed class ModSyncService
{
    /// <summary>
    /// The name of the <see cref="HttpClient"/> the sync talks to the Api with.
    /// </summary>
    public const string HttpClientName = nameof(ModSyncService);

    private const int DownloadParallelism = 4;
    private const int CopyBufferSize = 81920;
    // Round-trip: reads back as exactly the same time, on a device of any language.
    private const string SavedTimeFormat = "O";

    private static readonly JsonSerializerOptions JsonOptions = ApiJson.CreateOptions();

    private readonly IApiDiscovery _apiDiscovery;
    private readonly ModCatalogStore _modCatalogStore;
    private readonly ModGroupService _modGroupService;
    private readonly LocalModStorage _localModStorage;
    private readonly ModDirectoryLayout _modDirectoryLayout;
    private readonly IEventBus _eventBus;
    private readonly IProgressService _progressService;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ISettingsStore _settingsStore;
    private readonly TimeProvider _timeProvider;
    private readonly SemaphoreSlim _syncLock = new(1, 1);
    private volatile ModSyncStatus _status = ModSyncStatus.Factory.NotStarted();

    /// <param name="apiDiscovery">Finds the Api to sync with.</param>
    /// <param name="modCatalogStore">The phone's catalog.</param>
    /// <param name="modGroupService">The phone's copy of the mod groups, which follows the Api's with each sync.</param>
    /// <param name="localModStorage">The phone's copy of the mods' files.</param>
    /// <param name="modDirectoryLayout">How a mod's directory is laid out, for the images' names.</param>
    /// <param name="eventBus">Where the sync reports its status and the catalog's changes.</param>
    /// <param name="progressService">Where the sync reports its progress, as the operation <see cref="ModSyncProgressKind.Sync"/>.</param>
    /// <param name="httpClientFactory">Creates the client that talks to the Api (<see cref="HttpClientName"/>); its timeout is how long a request may take.</param>
    /// <param name="settingsStore">Remembers when the last sync was, for the app's next start.</param>
    /// <param name="timeProvider">The clock a sync's end is read from.</param>
    public ModSyncService(
        IApiDiscovery apiDiscovery,
        ModCatalogStore modCatalogStore,
        ModGroupService modGroupService,
        LocalModStorage localModStorage,
        ModDirectoryLayout modDirectoryLayout,
        IEventBus eventBus,
        IProgressService progressService,
        IHttpClientFactory httpClientFactory,
        ISettingsStore settingsStore,
        TimeProvider timeProvider)
    {
        _apiDiscovery = apiDiscovery;
        _modCatalogStore = modCatalogStore;
        _modGroupService = modGroupService;
        _localModStorage = localModStorage;
        _modDirectoryLayout = modDirectoryLayout;
        _eventBus = eventBus;
        _progressService = progressService;
        _httpClientFactory = httpClientFactory;
        _settingsStore = settingsStore;
        _timeProvider = timeProvider;

        // The library is synced as soon as the Api is found, whichever page is showing at that moment.
        _eventBus.Subscribe<ApiDiscoveryStateChanged>(OnApiDiscoveryStateChanged);
    }

    /// <summary>
    /// Where the sync stands since the app started; <see cref="LastSyncTime"/> is remembered longer.
    /// </summary>
    public ModSyncStatus Status => _status;

    /// <summary>
    /// When the last sync ran to its end, also one of an earlier run of the app; null when there was none.
    /// One that skipped mods or missed files counts, as it did update the library.
    /// </summary>
    public DateTimeOffset? LastSyncTime =>
        DateTimeOffset.TryParseExact(_settingsStore.Read(Setting.LastSyncTime), SavedTimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTimeOffset lastSyncTime)
            ? lastSyncTime
            : null;

    /// <summary>
    /// Sync with the Api that discovery found.
    /// Does nothing when a sync is already running.
    /// </summary>
    public async Task SyncAsync()
    {
        if (!await _syncLock.WaitAsync(0))
            return;

        try
        {
            if (_apiDiscovery.Api is not DiscoveredApi api)
            {
                SetStatus(ModSyncStatus.Factory.Failed(ModSyncFailure.NoApiFound));
                return;
            }

            // Ends on every path, after the status the sync ended with.
            using ProgressOperation operation = _progressService.StartOperation(ModSyncProgressKind.Sync);
            SetStatus(ModSyncStatus.Factory.Started());
            await SyncWithApiAsync(api, operation);
        }
        finally
        {
            _syncLock.Release();
        }
    }

    // The discovery reports from Android's own threads, and SyncAsync reports its own failures.
    private async Task OnApiDiscoveryStateChanged(ApiDiscoveryStateChanged discoveryChange)
    {
        if (discoveryChange.State != ApiDiscoveryState.Found)
            return;

        await SyncAsync();
    }

    // The whole plan is known at once, except the downloads, which are added once the mod list is fetched.
    private async Task SyncWithApiAsync(DiscoveredApi api, ProgressOperation operation)
    {
        try
        {
            ProgressStep modListStep = operation.AddGroup(ModSyncProgressKind.ModList).AddStep();
            ProgressStep catalogStep = operation.AddGroup(ModSyncProgressKind.Catalog).AddStep();
            ProgressGroup downloadsGroup = operation.AddGroup(ModSyncProgressKind.Downloads);

            modListStep.Start();
            List<Mod> remoteMods = await FetchModsAsync(api);
            modListStep.Finish();

            // The whole list is checked before anything on the phone changes: a mod the phone refuses is left out, and the others sync.
            IEnumerable<Mod> validModQuery =
                from mod in remoteMods
                where HasValidFilePaths(mod)
                select mod;

            List<Mod> validMods = validModQuery.ToList();
            int skippedModCount = remoteMods.Count - validMods.Count;

            IEnumerable<Guid> remoteIdQuery =
                from mod in remoteMods
                select mod.Id;

            // A skipped mod is still on the Api, so the phone keeps the version it already has.
            HashSet<Guid> remoteIds = remoteIdQuery.ToHashSet();

            catalogStep.Start();
            CatalogChanges changes = await UpdateLocalCatalogAsync(validMods, remoteIds);
            catalogStep.Finish();

            // After the mods, as the phone's groups only hold mods it has, and next to the downloads: groups that cannot be read stop no download, but the sync still fails.
            Task groupsRefresh = _modGroupService.RefreshAsync(api);
            Task<DownloadResult> downloading = DownloadMissingFilesAsync(api, validMods, downloadsGroup);
            await Task.WhenAll(downloading, groupsRefresh);
            DownloadResult downloads = await downloading;

            ModSyncResult result = new ModSyncResult(validMods.Count, changes.AddedMods.Count, changes.ChangedMods.Count, changes.RemovedMods.Count, downloads.DownloadedCount, downloads.FailedCount, skippedModCount);
            // Before the status, so whoever hears of the sync's end already reads its time.
            SaveLastSyncTime();
            if (skippedModCount > 0)
                SetStatus(ModSyncStatus.Factory.ModsSkipped(result));
            else if (downloads.FailedCount > 0)
                SetStatus(ModSyncStatus.Factory.FilesFailed(result));
            else
                SetStatus(ModSyncStatus.Factory.Synced(result));
        }
        // The error statuses are checked first: they are HttpRequestExceptions too.
        catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.ServiceUnavailable)
        {
            SetStatus(ModSyncStatus.Factory.Failed(ModSyncFailure.ApiCatalogUnavailable));
        }
        catch (HttpRequestException exception) when (exception.StatusCode is not null)
        {
            SetStatus(ModSyncStatus.Factory.Failed(ModSyncFailure.ApiError));
        }
        // HttpIOException (an answer cut off) is an IOException, but the Api's, not the phone's.
        catch (Exception exception) when (exception is HttpRequestException or HttpIOException or TaskCanceledException or WebException)
        {
            SetStatus(ModSyncStatus.Factory.Failed(ModSyncFailure.ApiUnreachable));
        }
        catch (JsonException)
        {
            SetStatus(ModSyncStatus.Factory.Failed(ModSyncFailure.InvalidAnswer));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            SetStatus(ModSyncStatus.Factory.Failed(ModSyncFailure.LocalStorageFailed));
        }
        catch (DatabaseRefusedException)
        {
            SetStatus(ModSyncStatus.Factory.Failed(ModSyncFailure.PhoneCatalogRefused));
        }
        catch (Exception)
        {
            // This is where a sync ends up in a state the user can see, so whatever else went wrong is reported here instead of leaving the chip on "Syncing...".
            SetStatus(ModSyncStatus.Factory.Failed(ModSyncFailure.Unexpected));
        }
    }

    private async Task<List<Mod>> FetchModsAsync(DiscoveredApi api)
    {
        using HttpRequestMessage request = new GetModsRequest().ToHttpRequest(api.BaseUri);
        using HttpResponseMessage response = await _httpClientFactory.CreateClient(HttpClientName).SendAsync(request);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<List<Mod>>(JsonOptions) ?? [];
    }

    // Whether the layout accepts every file path of the mod: a path that leaves the mod's directory is refused.
    private bool HasValidFilePaths(Mod mod)
    {
        try
        {
            foreach (ModFile file in mod.Files)
                _modDirectoryLayout.GetRelativeFilePath(file.TargetPath);

            return true;
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }

    // Adds new mods, updates the ones whose revision differs and removes the ones the Api no longer has (not in remoteIds), together with the local files that no
    //  longer belong to them.
    private async Task<CatalogChanges> UpdateLocalCatalogAsync(List<Mod> validMods, HashSet<Guid> remoteIds)
    {
        Dictionary<Guid, Mod> localMods = (await _modCatalogStore.GetModsAsync()).ToDictionary(mod => mod.Id);

        List<Mod> addedMods = [];
        List<Mod> changedMods = [];
        foreach (Mod remoteMod in validMods)
        {
            if (!localMods.TryGetValue(remoteMod.Id, out Mod? localMod))
            {
                addedMods.Add(remoteMod);
            }
            else if (localMod.Revision != remoteMod.Revision)
            {
                changedMods.Add(remoteMod);
                UpdateLocalFiles(localMod, remoteMod);
            }
            else
            {
                continue;
            }

            await _modCatalogStore.UpsertModAsync(remoteMod);
        }

        IEnumerable<Mod> goneModQuery =
            from mod in localMods.Values
            where !remoteIds.Contains(mod.Id)
            where mod.InstallState is null || !mod.InstallState.IsDeletedOnModServer
            select mod;

        // A mod that may still be in the game stays, marked, with its files and pictures, until it is uninstalled: without it nothing could take its files out again.
        // The store decides that from the stored install state, as the mod may have been uninstalled since this sync read it.
        List<Mod> removedMods = [];
        foreach (Mod goneMod in goneModQuery.ToList())
        {
            if (await _modCatalogStore.TryMarkDeletedOnModServerAsync(goneMod.Id))
            {
                changedMods.Add(goneMod);
                continue;
            }

            await _modCatalogStore.RemoveModAsync(goneMod.Id);
            _localModStorage.DeleteModDirectory(goneMod);
            removedMods.Add(goneMod);
        }

        CatalogChanges changes = new CatalogChanges(addedMods, changedMods, removedMods);
        _eventBus.Publish(new ModCatalogChanged(changes.AddedMods, changes.ChangedMods, changes.RemovedMods));

        return changes;
    }

    // The mod's directory follows its name, so a renamed mod's directory is renamed too.
    // Its preview and card image may have changed with it, and a file that changed (different hash or path) or is gone is downloaded again.
    private void UpdateLocalFiles(Mod localMod, Mod remoteMod)
    {
        string localDirectory = _localModStorage.GetModDirectory(localMod);
        string remoteDirectory = _localModStorage.GetModDirectory(remoteMod);

        if (localDirectory != remoteDirectory && Directory.Exists(localDirectory) && !Directory.Exists(remoteDirectory))
            Directory.Move(localDirectory, remoteDirectory);

        if (_localModStorage.FindPreview(remoteMod) is string preview)
            File.Delete(preview);

        if (_localModStorage.FindCardImage(remoteMod) is string cardImage)
            File.Delete(cardImage);

        foreach (ModFile localFile in localMod.Files)
        {
            ModFile? remoteFile = remoteMod.Files.FirstOrDefault(file => file.Id == localFile.Id);
            if (remoteFile is null || remoteFile.ContentHash != localFile.ContentHash || remoteFile.TargetPath != localFile.TargetPath)
                DeleteLocalFile(_localModStorage.GetFilePath(remoteMod, localFile));
        }
    }

    private static void DeleteLocalFile(string path)
    {
        if (File.Exists(path))
            File.Delete(path);
    }

    // Images and mod files are downloaded the same way: the small card images first, then the previews, so the library looks right early.
    // Every download is planned as a step in downloadsGroup before the first one starts, so the total is right from then on.
    private async Task<DownloadResult> DownloadMissingFilesAsync(DiscoveredApi api, List<Mod> remoteMods, ProgressGroup downloadsGroup)
    {
        IEnumerable<FileDownload> query =
            from download in GetCardImageDownloads(remoteMods).Concat(GetPreviewDownloads(remoteMods)).Concat(GetModFileDownloads(remoteMods))
            where !download.IsOnPhone()
            select download;

        List<FileDownload> missingDownloads = query.ToList();

        IEnumerable<ProgressStep> stepQuery =
            from download in missingDownloads
            select downloadsGroup.AddStep(download.ModId);

        List<ProgressStep> steps = stepQuery.ToList();

        int downloadedCount = 0;
        int failedCount = 0;

        using SemaphoreSlim limit = new(DownloadParallelism);
        await Task.WhenAll(missingDownloads.Zip(steps, DownloadOneAsync));

        return new DownloadResult(downloadedCount, failedCount);

        async Task DownloadOneAsync(FileDownload download, ProgressStep step)
        {
            await limit.WaitAsync();
            try
            {
                step.Start();
                await DownloadAsync(api, download);
                Interlocked.Increment(ref downloadedCount);
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or IOException or WebException)
            {
                // One file failing does not stop the others; it is tried again by the next sync.
                Interlocked.Increment(ref failedCount);
            }
            finally
            {
                // A failed file counts as done for the progress; the result counts it as failed.
                step.Finish();
                limit.Release();
            }
        }
    }

    private IEnumerable<FileDownload> GetCardImageDownloads(List<Mod> mods) =>
        from mod in mods
        where mod.HasCardImage
        select FileDownload.Factory.ForCardImage(mod, _localModStorage, _modDirectoryLayout);

    private IEnumerable<FileDownload> GetPreviewDownloads(List<Mod> mods) =>
        from mod in mods
        where mod.HasPreviewImage
        select FileDownload.Factory.ForPreview(mod, _localModStorage, _modDirectoryLayout);

    private IEnumerable<FileDownload> GetModFileDownloads(List<Mod> mods) =>
        from mod in mods
        from file in mod.Files
        select FileDownload.Factory.ForFile(mod, file, _localModStorage, _modDirectoryLayout);

    // Written to a temporary file first, so an interrupted download never leaves a half file that counts as present, and checked against the expected hash (when there
    //  is one) before it is moved into place.
    private async Task DownloadAsync(DiscoveredApi api, FileDownload download)
    {
        using HttpRequestMessage request = download.Request.ToHttpRequest(api.BaseUri);
        using HttpResponseMessage response = await _httpClientFactory.CreateClient(HttpClientName).SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
        response.EnsureSuccessStatusCode();

        string targetPath = download.GetTargetPath(response.Content.Headers.ContentType?.MediaType);
        Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);
        string temporaryPath = $"{targetPath}.download";

        try
        {
            string hash = await CopyToFileAsync(response, temporaryPath);

            if (download.ExpectedHash is not null && !string.Equals(hash, download.ExpectedHash, StringComparison.OrdinalIgnoreCase))
                throw new IOException($"The downloaded file has hash {hash}, expected {download.ExpectedHash}.");

            File.Move(temporaryPath, targetPath, overwrite: true);
        }
        catch
        {
            // A failed or interrupted download leaves nothing behind.
            DeleteLocalFile(temporaryPath);
            throw;
        }
    }

    // Returns the SHA-256 (lowercase hex) of what was written.
    private static async Task<string> CopyToFileAsync(HttpResponseMessage response, string path)
    {
        using IncrementalHash hasher = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        await using Stream source = await response.Content.ReadAsStreamAsync();
        await using FileStream target = File.Create(path);

        byte[] buffer = new byte[CopyBufferSize];
        int readCount;
        while ((readCount = await source.ReadAsync(buffer)) > 0)
        {
            hasher.AppendData(buffer, 0, readCount);
            await target.WriteAsync(buffer.AsMemory(0, readCount));
        }

        return Convert.ToHexStringLower(hasher.GetHashAndReset());
    }

    private void SaveLastSyncTime() =>
        _settingsStore.Write(Setting.LastSyncTime, _timeProvider.GetUtcNow().ToString(SavedTimeFormat, CultureInfo.InvariantCulture));

    private void SetStatus(ModSyncStatus status)
    {
        _status = status;
        _eventBus.Publish(new SyncStateChanged(status));
    }

    private sealed class CatalogChanges
    {
        public List<Mod> AddedMods { get; }

        public List<Mod> ChangedMods { get; }

        public List<Mod> RemovedMods { get; }

        public CatalogChanges(List<Mod> addedMods, List<Mod> changedMods, List<Mod> removedMods)
        {
            AddedMods = addedMods;
            ChangedMods = changedMods;
            RemovedMods = removedMods;
        }
    }

    private sealed class DownloadResult
    {
        public int DownloadedCount { get; }

        public int FailedCount { get; }

        public DownloadResult(int downloadedCount, int failedCount)
        {
            DownloadedCount = downloadedCount;
            FailedCount = failedCount;
        }
    }

    // One file to fetch from the Api: a preview image, a card image or a mod's bundle file, all going into the mod's directory.
    private sealed class FileDownload
    {
        private readonly ModDirectoryLayout _modDirectoryLayout;
        private readonly string _modDirectory;
        private readonly string? _filePath;
        // For an image, which has no path of its own: its name without the extension (preview, card).
        private readonly string _imageFileName;

        public ApiRequest Request { get; }

        /// <summary>
        /// The mod the file belongs to.
        /// </summary>
        public Guid ModId { get; }

        /// <summary>
        /// SHA-256 the file must have, or null when the Api does not publish one (images).
        /// </summary>
        public string? ExpectedHash { get; }

        /// <summary>
        /// The size the file must have, or null when the Api does not publish one (images).
        /// </summary>
        public long? ExpectedLength { get; }

        private FileDownload(
            ModDirectoryLayout modDirectoryLayout,
            ApiRequest request,
            Guid modId,
            string modDirectory,
            string? filePath,
            string imageFileName,
            string? expectedHash,
            long? expectedLength)
        {
            _modDirectoryLayout = modDirectoryLayout;
            Request = request;
            ModId = modId;
            _modDirectory = modDirectory;
            _filePath = filePath;
            _imageFileName = imageFileName;
            ExpectedHash = expectedHash;
            ExpectedLength = expectedLength;
        }

        /// <summary>
        /// Whether the file is already on the phone (with the right size, when the size is known).
        /// </summary>
        public bool IsOnPhone()
        {
            if (_filePath is null)
                return _modDirectoryLayout.FindImage(_modDirectory, _imageFileName) is not null;

            FileInfo file = new(_filePath);

            return file.Exists && (ExpectedLength is null || file.Length == ExpectedLength);
        }

        /// <summary>
        /// Where the file goes; for an image the extension follows the content type the Api answered with.
        /// </summary>
        public string GetTargetPath(string? contentType) =>
            _filePath ?? Path.Combine(_modDirectory, _imageFileName + _modDirectoryLayout.GetPreviewExtension(contentType));

        /// <summary>
        /// Creates the downloads of a mod's bundle file, its preview and its card image.
        /// </summary>
        public static class Factory
        {
            public static FileDownload ForFile(Mod mod, ModFile file, LocalModStorage localModStorage, ModDirectoryLayout modDirectoryLayout) =>
                new FileDownload(
                    modDirectoryLayout,
                    new GetModFileRequest(mod.Id, file.Id),
                    mod.Id,
                    localModStorage.GetModDirectory(mod),
                    localModStorage.GetFilePath(mod, file),
                    string.Empty,
                    file.ContentHash,
                    file.ContentLength);

            // An image has no path of its own: its extension depends on what the Api sends.
            public static FileDownload ForPreview(Mod mod, LocalModStorage localModStorage, ModDirectoryLayout modDirectoryLayout) =>
                new FileDownload(
                    modDirectoryLayout,
                    new GetModPreviewRequest(mod.Id),
                    mod.Id,
                    localModStorage.GetModDirectory(mod),
                    null,
                    ModDirectoryNames.PreviewFileName,
                    null,
                    null);

            public static FileDownload ForCardImage(Mod mod, LocalModStorage localModStorage, ModDirectoryLayout modDirectoryLayout) =>
                new FileDownload(
                    modDirectoryLayout,
                    new GetModCardImageRequest(mod.Id),
                    mod.Id,
                    localModStorage.GetModDirectory(mod),
                    null,
                    ModDirectoryNames.CardImageFileName,
                    null,
                    null);
        }
    }
}
