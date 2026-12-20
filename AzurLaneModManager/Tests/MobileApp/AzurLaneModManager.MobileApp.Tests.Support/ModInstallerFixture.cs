using System.Security.Cryptography;
using System.Text;
using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.AzurLaneFiles.HashLists;
using AzurLaneModManager.Events;
using AzurLaneModManager.MobileApp.ModInstall;
using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Data;
using AzurLaneModManager.Mods.Install;
using AzurLaneModManager.Progress.Snapshots;
using AzurLaneModManager.Progress;
using AzurLaneModManager.Tests.Support.Catalogs;
using AzurLaneModManager.Tests.Support;
using Xunit;

namespace AzurLaneModManager.MobileApp.Tests.Support;

/// <summary>
/// A <see cref="ModInstaller"/> wired up the way the app does it, over a catalog database and the phone's copy of the mods in a temporary directory, with the
///  game's files, the process check and the launcher faked, and the real progress service.
/// Records the progress events and the progress service's changes.
/// Dispose to delete everything.
/// </summary>
public sealed class ModInstallerFixture : IAsyncDisposable
{
    private readonly ModCatalogFixture _catalog;
    private readonly TemporaryDirectory _phoneDirectory;
    private readonly Lock _eventLock = new();
    private readonly List<ModInstallProgressChanged> _progressEvents = [];
    private readonly List<ProgressChanged> _progressChanges = [];
    private readonly List<ProgressSnapshot> _progressSnapshots = [];
    private readonly List<Exception> _handlerFailures = [];

    public ModInstallerFixture()
    {
        _catalog = new ModCatalogFixture();
        _phoneDirectory = new TemporaryDirectory();

        LocalModStorage = new LocalModStorage(Path.Combine(_phoneDirectory.Path, "ModLibrary"), new ModDirectoryLayout());
        EventBus = new EventBus(null, RecordHandlerFailure);
        EventBus.Subscribe<ModInstallProgressChanged>(RecordProgress);
        ProgressService = new ProgressService(EventBus);
        // On the publishing thread, so each snapshot is taken right after the change it records.
        EventBus.Subscribe<ProgressChanged>(RecordProgressChange, EventDelivery.OnPublishingThread);
        GameHashListReader hashListReader = new GameHashListReader(GameFiles, new GameHashListParser());
        ModInstaller = new ModInstaller(GameFiles, GameFiles, hashListReader, ModCatalogStore, LocalModStorage, GameLauncher, ProcessChecker, EventBus, ProgressService);
    }

    public ModInstaller ModInstaller { get; }

    public ModCatalogStore ModCatalogStore => _catalog.ModCatalogStore;

    public SentGameFileStore SentGameFileStore => _catalog.SentGameFileStore;

    public LocalModStorage LocalModStorage { get; }

    public EventBus EventBus { get; }

    public ProgressService ProgressService { get; }

    public FakeGameFileSystem GameFiles { get; } = new FakeGameFileSystem();

    public FakeGameProcessChecker ProcessChecker { get; } = new FakeGameProcessChecker();

    public FakeGameLauncher GameLauncher { get; } = new FakeGameLauncher();

    /// <summary>
    /// The progress events published so far, in order.
    /// </summary>
    public IReadOnlyList<ModInstallProgressChanged> ProgressEvents
    {
        get
        {
            lock (_eventLock)
                return _progressEvents.ToList();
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
    /// The operation each progress change was about, as it was right after the change, in the order of the changes; none for a change that ended an operation.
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

    /// <summary>
    /// The full path in the game's files for a mod file's target path.
    /// </summary>
    public static string GamePath(string targetPath) =>
        $"{AzurLaneGamePaths.GameFilesPath}/{targetPath}";

    /// <summary>
    /// The content a mod made by <see cref="AddModAsync"/> has for this target path: different for every mod and path.
    /// </summary>
    public static byte[] ContentOf(string modName, string targetPath) =>
        Encoding.UTF8.GetBytes($"{modName} for {targetPath}");

    /// <summary>
    /// Puts the file a mod made by <see cref="AddModAsync"/> with this name has at this target path into the game, without going through the installer, as a user
    ///  copying it in by hand does.
    /// </summary>
    public void PutInGame(string modName, string targetPath) =>
        GameFiles.SetFile(GamePath(targetPath), ContentOf(modName, targetPath));

    /// <summary>
    /// Writes the game's hash list, naming each of <paramref name="files"/> with its size and MD5 as the game's own file at that target path.
    /// </summary>
    public void SetGameHashList(IReadOnlyList<(string TargetPath, byte[] Content)> files)
    {
        IEnumerable<string> lineQuery =
            from file in files
            select $"{file.TargetPath[(AzurLaneFileConstants.AssetBundlesDirectory.Length + 1)..]},{file.Content.Length},{Convert.ToHexStringLower(MD5.HashData(file.Content))}\n";

        GameFiles.SetFile($"{AzurLaneGamePaths.GameFilesPath}/hashes.csv", Encoding.UTF8.GetBytes(string.Concat(lineQuery)));
    }

    /// <summary>
    /// Adds a mod with a file per target path to the catalog and, unless <paramref name="isSynced"/> is false, puts its files on the phone.
    /// Returns the mod as the catalog has it (with its install state).
    /// </summary>
    public async Task<Mod> AddModAsync(string name, IReadOnlyList<string> targetPaths, bool isSynced = true)
    {
        Guid modId = Guid.NewGuid();
        Mod mod = new Mod
        {
            Id = modId,
            Name = name,
            Category = ModConstants.Categories.Skin,
            Revision = 1,
            Files = targetPaths.Select(BuildFile).ToList()
        };

        await ModCatalogStore.AddModAsync(mod, TestContext.Current.CancellationToken);

        if (isSynced)
        {
            foreach (ModFile file in mod.Files)
                PutOnPhone(mod, file);
        }

        return await GetModAsync(modId);

        ModFile BuildFile(string targetPath)
        {
            byte[] content = ContentOf(name, targetPath);

            return new ModFile
            {
                Id = Guid.NewGuid(),
                ModId = modId,
                TargetPath = targetPath,
                ContentHash = Convert.ToHexStringLower(SHA256.HashData(content)),
                ContentLength = content.Length
            };
        }
    }

    /// <summary>
    /// Brings an edited version of the mod, as a sync would: its files become one per target path, with content of <paramref name="version"/> (<see cref="ContentOf"/>
    ///  with that name), and they are put on the phone.
    /// A path the mod had keeps its file's id.
    /// Returns the mod as the catalog has it now.
    /// </summary>
    public async Task<Mod> EditModAsync(Mod mod, string version, IReadOnlyList<string> targetPaths)
    {
        Mod current = await GetModAsync(mod.Id);
        Mod edited = new Mod
        {
            Id = current.Id,
            Name = current.Name,
            Category = current.Category,
            Revision = current.Revision + 1,
            Files = targetPaths.Select(BuildFile).ToList()
        };

        await ModCatalogStore.UpsertModAsync(edited, TestContext.Current.CancellationToken);

        foreach (ModFile file in edited.Files)
        {
            string path = LocalModStorage.GetFilePath(edited, file);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, ContentOf(version, file.TargetPath));
        }

        return await GetModAsync(mod.Id);

        ModFile BuildFile(string targetPath)
        {
            byte[] content = ContentOf(version, targetPath);
            ModFile? earlierFile = current.Files.FirstOrDefault(file => file.TargetPath == targetPath);

            return new ModFile
            {
                Id = earlierFile?.Id ?? Guid.NewGuid(),
                ModId = current.Id,
                TargetPath = targetPath,
                ContentHash = Convert.ToHexStringLower(SHA256.HashData(content)),
                ContentLength = content.Length
            };
        }
    }

    /// <summary>
    /// The mod as the catalog has it now.
    /// </summary>
    public async Task<Mod> GetModAsync(Guid modId)
    {
        Mod? mod = await ModCatalogStore.GetModAsync(modId, TestContext.Current.CancellationToken);

        return mod ?? throw new InvalidOperationException($"The catalog has no mod {modId}.");
    }

    public async Task<ModInstallStatus> GetStatusAsync(Mod mod)
    {
        Mod current = await GetModAsync(mod.Id);

        return current.InstallState?.Status ?? ModInstallStatus.NotInstalled;
    }

    public Task SetStatusAsync(Mod mod, ModInstallStatus status) =>
        ModCatalogStore.SetInstallStateAsync(mod.Id, status, TestContext.Current.CancellationToken);

    /// <summary>
    /// Installs the mod as the catalog has it now (the app always passes a fresh copy).
    /// </summary>
    public async Task InstallAsync(Mod mod, bool replaceConflicts = false)
    {
        Mod current = await GetModAsync(mod.Id);
        ModInstallReplacement replacement = replaceConflicts ? ModInstallReplacement.InstalledModsAndUnknownModdedFiles : ModInstallReplacement.Nothing;
        await ModInstaller.InstallAsync(current, replacement, TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Uninstalls the mod as the catalog has it now.
    /// </summary>
    public async Task UninstallAsync(Mod mod)
    {
        Mod current = await GetModAsync(mod.Id);
        await ModInstaller.UninstallAsync(current, TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Whether every file of the mod is in the game with the mod's own content.
    /// </summary>
    public bool IsInGame(Mod mod) =>
        mod.Files.All(file => GameFiles.GetFile(GamePath(file.TargetPath)) is byte[] content && content.SequenceEqual(ContentOf(mod.Name, file.TargetPath)));

    /// <summary>
    /// Whether none of the mod's files is in the game (whatever its content).
    /// </summary>
    public bool IsNotInGame(Mod mod) =>
        mod.Files.All(file => GameFiles.GetFile(GamePath(file.TargetPath)) is null);

    public async ValueTask DisposeAsync()
    {
        await _catalog.DisposeAsync();
        _phoneDirectory.Dispose();
    }

    private void PutOnPhone(Mod mod, ModFile file)
    {
        string path = LocalModStorage.GetFilePath(mod, file);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, ContentOf(mod.Name, file.TargetPath));
    }

    private void RecordProgress(ModInstallProgressChanged progress)
    {
        lock (_eventLock)
            _progressEvents.Add(progress);
    }

    // The snapshot is taken under the lock, so the list's order is the order of the states it shows, also when two operations publish at the same time.
    private void RecordProgressChange(ProgressChanged progressChange)
    {
        lock (_eventLock)
        {
            _progressChanges.Add(progressChange);
            if (ProgressService.GetOperation(progressChange.OperationId) is ProgressSnapshot snapshot)
                _progressSnapshots.Add(snapshot);
        }
    }

    private void RecordHandlerFailure(Exception exception)
    {
        lock (_eventLock)
            _handlerFailures.Add(exception);
    }
}
