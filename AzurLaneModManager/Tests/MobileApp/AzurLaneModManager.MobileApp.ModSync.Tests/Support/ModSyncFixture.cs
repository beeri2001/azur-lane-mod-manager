using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.Events;
using AzurLaneModManager.MobileApp.ModInstall;
using AzurLaneModManager.ModGroups;
using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Data;
using AzurLaneModManager.Progress.Snapshots;
using AzurLaneModManager.Progress;
using AzurLaneModManager.Tests.Support.Bundles;
using AzurLaneModManager.Tests.Support.Catalogs;
using AzurLaneModManager.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.MobileApp.ModSync.Tests.Support;

/// <summary>
/// A <see cref="ModSyncService"/> wired up the way the app does it, syncing with the real Api running in-process: the Api's data in one temporary directory, the
///  phone's catalog and its copy of the mods in others.
/// Requests pass through a <see cref="FaultInjectingHandler"/>, discovery is faked, and the event bus and the progress service are the real ones.
/// Records the statuses, the catalog changes and the progress the sync publishes.
/// Dispose to stop the Api and delete everything.
/// </summary>
internal sealed class ModSyncFixture : IAsyncDisposable
{
    private readonly TemporaryDirectory _apiDirectory;
    private readonly ModCatalogFixture _phoneCatalog;
    private readonly TemporaryDirectory _phoneDirectory;
    private readonly HttpClient _httpClient;
    private readonly ModDirectoryLayout _modDirectoryLayout = new ModDirectoryLayout();
    private readonly Lock _eventLock = new();
    private readonly List<ModSyncStatus> _statuses = [];
    private readonly List<ModCatalogChanged> _catalogChanges = [];
    private readonly List<ProgressChanged> _progressChanges = [];
    private readonly List<ProgressSnapshot> _progressSnapshots = [];
    private readonly List<Exception> _handlerFailures = [];
    private TaskCompletionSource<ModSyncStatus>? _syncEnd;

    private ModSyncFixture(TemporaryDirectory apiDirectory, ApiTestHost api)
    {
        _apiDirectory = apiDirectory;
        Api = api;

        _phoneCatalog = new ModCatalogFixture();
        _phoneDirectory = new TemporaryDirectory();
        _httpClient = api.CreateClient(Handler);
        LocalModStorage = new LocalModStorage(Path.Combine(_phoneDirectory.Path, "ModLibrary"), _modDirectoryLayout);
        Discovery = new FakeApiDiscovery { State = ApiDiscoveryState.Found, Api = new DiscoveredApi("Test Api", _httpClient.BaseAddress!) };
        EventBus = new EventBus(null, RecordHandlerFailure);
        EventBus.Subscribe<SyncStateChanged>(RecordStatus);
        EventBus.Subscribe<ModCatalogChanged>(RecordCatalogChange);
        ProgressService = new ProgressService(EventBus);
        // On the publishing thread, so each snapshot is taken right after the change it records.
        EventBus.Subscribe<ProgressChanged>(RecordProgress, EventDelivery.OnPublishingThread);
        ModGroupService = new ModGroupService(new ModGroupClient(new FakeHttpClientFactory(_httpClient)), _phoneCatalog.ModGroupStore, Discovery, EventBus);
        ModSyncService = CreateModSyncService(EventBus);
    }

    public ApiTestHost Api { get; }

    public FaultInjectingHandler Handler { get; } = new FaultInjectingHandler();

    public FakeApiDiscovery Discovery { get; }

    public EventBus EventBus { get; }

    public ProgressService ProgressService { get; }

    public ModSyncService ModSyncService { get; }

    /// <summary>
    /// What the app remembers on the phone between runs.
    /// </summary>
    public InMemorySettingsStore SettingsStore { get; } = new InMemorySettingsStore();

    public SettableTimeProvider Clock { get; } = new SettableTimeProvider();

    /// <summary>
    /// The phone's copy of the mod groups.
    /// </summary>
    public ModGroupService ModGroupService { get; }

    /// <summary>
    /// The phone's catalog.
    /// </summary>
    public ModCatalogStore PhoneCatalog => _phoneCatalog.ModCatalogStore;

    /// <summary>
    /// Where the phone's catalog is; the file does not exist before the first sync opens it.
    /// </summary>
    public string PhoneCatalogPath => _phoneCatalog.DatabasePath;

    /// <summary>
    /// The phone's copy of the mods.
    /// </summary>
    public LocalModStorage LocalModStorage { get; }

    /// <summary>
    /// The statuses the sync published so far, in order.
    /// </summary>
    public IReadOnlyList<ModSyncStatus> Statuses
    {
        get
        {
            lock (_eventLock)
                return _statuses.ToList();
        }
    }

    /// <summary>
    /// The catalog changes the sync published so far, in order.
    /// </summary>
    public IReadOnlyList<ModCatalogChanged> CatalogChanges
    {
        get
        {
            lock (_eventLock)
                return _catalogChanges.ToList();
        }
    }

    /// <summary>
    /// The progress changes the progress service published so far, in order.
    /// </summary>
    public IReadOnlyList<ProgressChanged> ProgressChanges
    {
        get
        {
            lock (_eventLock)
                return _progressChanges.ToList();
        }
    }

    /// <summary>
    /// The sync's operation as it was right after each of its progress changes, in the order of the changes; none for the change that ended it.
    /// </summary>
    public IReadOnlyList<ProgressSnapshot> ProgressSnapshots
    {
        get
        {
            lock (_eventLock)
                return _progressSnapshots.ToList();
        }
    }

    /// <summary>
    /// The exceptions thrown by event handlers; a test expects none.
    /// </summary>
    public IReadOnlyList<Exception> HandlerFailures
    {
        get
        {
            lock (_eventLock)
                return _handlerFailures.ToList();
        }
    }

    private ModLibraryStorage ApiStorage => Api.Services.GetRequiredService<ModLibraryStorage>();

    private ModCatalogStore ApiCatalog => Api.Services.GetRequiredService<ModCatalogStore>();

    /// <summary>
    /// The sync service as the app's next start creates it: new, with what the phone kept.
    /// </summary>
    public ModSyncService CreateModSyncServiceOfNextStart() =>
        CreateModSyncService(new EventBus(null, RecordHandlerFailure));

    /// <summary>
    /// Run one sync to its end and return the status it ended with.
    /// </summary>
    public async Task<ModSyncStatus> SyncAsync()
    {
        await ModSyncService.SyncAsync();

        return ModSyncService.Status;
    }

    /// <summary>
    /// Completes with the status of the next sync that ends (synced or failed) after this call; for a sync the test does not start itself.
    /// </summary>
    public Task<ModSyncStatus> WatchForSyncEndAsync()
    {
        TaskCompletionSource<ModSyncStatus> syncEnd = new TaskCompletionSource<ModSyncStatus>(TaskCreationOptions.RunContinuationsAsynchronously);

        lock (_eventLock)
            _syncEnd = syncEnd;

        return syncEnd.Task.WaitAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Upload the mod to the Api and commit it.
    /// Returns the mod as the Api has it.
    /// </summary>
    public Task<Mod> AddModOnApiAsync(TestMod testMod) =>
        testMod.UploadAndCommitAsync(Api);

    public async Task RemoveModOnApiAsync(Mod mod)
    {
        using HttpResponseMessage response = await Api.SendAsync(new DeleteModRequest(mod.Id));
        response.EnsureSuccessStatusCode();
    }

    /// <summary>
    /// Give one of the mod's files new content on the Api, the way an edit would: the file is stored again and the mod gets a higher revision.
    /// Returns the mod as the Api has it now.
    /// </summary>
    public async Task<Mod> ChangeFileOnApiAsync(Mod mod, string targetPath, byte[] content)
    {
        Mod apiMod = await GetApiModAsync(mod.Id);
        ModFile file = apiMod.Files.Single(candidate => candidate.TargetPath == targetPath);
        (string hash, long length) = await ApiStorage.SaveFileAsync(apiMod, targetPath, new MemoryStream(content), TestContext.Current.CancellationToken);
        file.ContentHash = hash;
        file.ContentLength = length;

        return await SaveOnApiAsync(apiMod);
    }

    /// <summary>
    /// Rename the mod on the Api: its directory moves with its name, and it gets a higher revision.
    /// Returns the mod as the Api has it now.
    /// </summary>
    public async Task<Mod> RenameOnApiAsync(Mod mod, string newName)
    {
        Mod apiMod = await GetApiModAsync(mod.Id);
        string oldDirectory = ApiStorage.GetModDirectory(apiMod);
        apiMod.Name = newName;
        Directory.Move(oldDirectory, ApiStorage.GetModDirectory(apiMod));

        return await SaveOnApiAsync(apiMod);
    }

    /// <summary>
    /// Give the mod a new preview image on the Api, with a higher revision.
    /// Returns the mod as the Api has it now.
    /// </summary>
    public async Task<Mod> ReplacePreviewOnApiAsync(Mod mod, byte[] image)
    {
        Mod apiMod = await GetApiModAsync(mod.Id);
        await ApiStorage.SavePreviewAsync(apiMod, new MemoryStream(image), TestContext.Current.CancellationToken);
        apiMod.HasPreviewImage = true;

        return await SaveOnApiAsync(apiMod);
    }

    /// <summary>
    /// Give the mod a new card image on the Api, or take it away (<paramref name="image"/> null), with a higher revision.
    /// Returns the mod as the Api has it now.
    /// </summary>
    public async Task<Mod> SetCardImageOnApiAsync(Mod mod, byte[]? image)
    {
        Mod apiMod = await GetApiModAsync(mod.Id);
        if (image is not null)
        {
            await ApiStorage.SaveCardImageAsync(apiMod, new MemoryStream(image), TestContext.Current.CancellationToken);
        }
        else
        {
            string? cardImage = ApiStorage.FindCardImage(apiMod);
            if (cardImage is not null)
                File.Delete(cardImage);
        }

        apiMod.HasCardImage = image is not null;

        return await SaveOnApiAsync(apiMod);
    }

    /// <summary>
    /// Take the mod's preview image away on the Api, with a higher revision.
    /// Returns the mod as the Api has it now.
    /// </summary>
    public async Task<Mod> RemovePreviewOnApiAsync(Mod mod)
    {
        Mod apiMod = await GetApiModAsync(mod.Id);
        string? preview = ApiStorage.FindPreview(apiMod);
        if (preview is not null)
            File.Delete(preview);

        apiMod.HasPreviewImage = false;

        return await SaveOnApiAsync(apiMod);
    }

    /// <summary>
    /// The mods in the phone's catalog.
    /// </summary>
    public Task<IReadOnlyList<Mod>> GetPhoneModsAsync() =>
        PhoneCatalog.GetModsAsync(TestContext.Current.CancellationToken);

    /// <summary>
    /// The phone's catalog has the same mods as the Api's: the same names, revisions, previews and files.
    /// </summary>
    public async Task AssertPhoneCatalogMatchesApiAsync()
    {
        List<Mod> apiMods = await Api.GetModsAsync();
        IReadOnlyList<Mod> phoneMods = await GetPhoneModsAsync();

        Assert.Equal(Describe(apiMods), Describe(phoneMods));

        static List<string> Describe(IEnumerable<Mod> mods)
        {
            IEnumerable<string> query =
                from mod in mods
                orderby mod.Id
                select $"{mod.Id} {mod.Name} r{mod.Revision} preview={mod.HasPreviewImage} files={DescribeFiles(mod)}";

            return query.ToList();
        }

        static string DescribeFiles(Mod mod)
        {
            IEnumerable<string> query =
                from file in mod.Files
                orderby file.Id
                select $"{file.Id}:{file.TargetPath}:{file.ContentHash}:{file.ContentLength}";

            return string.Join(", ", query);
        }
    }

    /// <summary>
    /// Where the phone keeps this file of the mod.
    /// </summary>
    public string GetPhoneFilePath(Mod mod, ModFile file) =>
        LocalModStorage.GetFilePath(mod, file);

    /// <summary>
    /// Whether every file of the mod is on the phone with the hash the mod names.
    /// </summary>
    public bool HasAllFilesOnPhone(Mod mod)
    {
        return mod.Files.All(IsOnPhone);

        bool IsOnPhone(ModFile file)
        {
            string path = GetPhoneFilePath(mod, file);

            return File.Exists(path) && TestMod.HashOf(File.ReadAllBytes(path)) == file.ContentHash;
        }
    }

    /// <summary>
    /// The files anywhere in the phone's directory that a download left unfinished.
    /// </summary>
    public IReadOnlyList<string> FindUnfinishedDownloads() =>
        Directory.GetFiles(_phoneDirectory.Path, "*.download", SearchOption.AllDirectories);

    /// <summary>
    /// The files in the phone's directory that are not inside its copy of the mods.
    /// </summary>
    public IReadOnlyList<string> FindFilesOutsideModLibrary()
    {
        string modLibraryDirectory = Path.Combine(_phoneDirectory.Path, "ModLibrary") + Path.DirectorySeparatorChar;

        IEnumerable<string> query =
            from path in Directory.GetFiles(_phoneDirectory.Path, "*", SearchOption.AllDirectories)
            where !path.StartsWith(modLibraryDirectory, StringComparison.OrdinalIgnoreCase)
            select path;

        return query.ToList();
    }

    public async ValueTask DisposeAsync()
    {
        _httpClient.Dispose();
        Handler.Dispose();
        await Api.DisposeAsync();
        await _phoneCatalog.DisposeAsync();
        _phoneDirectory.Dispose();
        _apiDirectory.Dispose();
    }

    private ModSyncService CreateModSyncService(EventBus eventBus) =>
        new ModSyncService(
            Discovery,
            PhoneCatalog,
            ModGroupService,
            LocalModStorage,
            _modDirectoryLayout,
            eventBus,
            ProgressService,
            new FakeHttpClientFactory(_httpClient),
            SettingsStore,
            Clock);

    private async Task<Mod> GetApiModAsync(Guid modId)
    {
        Mod? mod = await ApiCatalog.GetModAsync(modId, TestContext.Current.CancellationToken);

        return mod ?? throw new InvalidOperationException($"The Api has no mod {modId}.");
    }

    private async Task<Mod> SaveOnApiAsync(Mod apiMod)
    {
        apiMod.Revision++;
        await ApiCatalog.UpsertModAsync(apiMod, TestContext.Current.CancellationToken);

        return await GetApiModAsync(apiMod.Id);
    }

    private void RecordStatus(SyncStateChanged syncChange)
    {
        TaskCompletionSource<ModSyncStatus>? syncEnd = null;

        lock (_eventLock)
        {
            _statuses.Add(syncChange.Status);
            if (syncChange.Status.State is ModSyncState.Synced or ModSyncState.Failed)
            {
                syncEnd = _syncEnd;
                _syncEnd = null;
            }
        }

        syncEnd?.TrySetResult(syncChange.Status);
    }

    private void RecordCatalogChange(ModCatalogChanged catalogChange)
    {
        lock (_eventLock)
            _catalogChanges.Add(catalogChange);
    }

    // The snapshot is taken under the lock, so the list's order is the order of the states it shows, also when the parallel downloads publish at the same time.
    private void RecordProgress(ProgressChanged progressChange)
    {
        lock (_eventLock)
        {
            _progressChanges.Add(progressChange);
            if (progressChange.Kind is not ModSyncProgressKind.Sync)
                return;

            if (ProgressService.GetOperation(progressChange.OperationId) is ProgressSnapshot snapshot)
                _progressSnapshots.Add(snapshot);
        }
    }

    private void RecordHandlerFailure(Exception exception)
    {
        lock (_eventLock)
            _handlerFailures.Add(exception);
    }

    /// <summary>
    /// Starts the fixture.
    /// </summary>
    public static class Factory
    {
        /// <summary>
        /// Start an empty Api and a phone that has never synced, with discovery having found the Api.
        /// </summary>
        public static async Task<ModSyncFixture> StartAsync()
        {
            TemporaryDirectory apiDirectory = new TemporaryDirectory();
            try
            {
                ApiTestHost api = await ApiTestHost.StartAsync(apiDirectory.Path);

                return new ModSyncFixture(apiDirectory, api);
            }
            catch
            {
                apiDirectory.Dispose();

                throw;
            }
        }
    }
}
