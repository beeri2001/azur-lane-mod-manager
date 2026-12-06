using AzurLaneModManager.ApiContract.LibraryStorage;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.AzurLaneFiles.HashLists;
using AzurLaneModManager.MobileApp.Tests.Support;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.MobileApp.GameFileImport.Tests.Support;

/// <summary>
/// The import from Android wired up the way the app does it, on top of the installer's fixture (the catalog, the game's files in memory, the real installer and
///  progress service), with a mod server in memory that the discovery found.
/// Dispose to delete everything.
/// </summary>
internal sealed class GameFileImportFixture : IAsyncDisposable
{
    private readonly HttpClient _client;

    public GameFileImportFixture()
    {
        _client = new HttpClient(ModServer) { BaseAddress = FakeModServer.BaseUri };

        GameHashListReader hashListReader = new GameHashListReader(Installer.GameFiles, new GameHashListParser());
        Scanner = new GameFileScanner(Installer.GameFiles, hashListReader, Installer.ModInstaller, Installer.SentGameFileStore, Installer.GameLauncher, Installer.ProgressService, new BundleNameParser());
        Sender = new GameFileSender(Installer.GameFiles, Installer.SentGameFileStore, new FakeHttpClientFactory(_client), Installer.ProgressService, new UploadSpaceRule(), new BundleNameParser());
        Service = new GameFileImportService(Scanner, Sender, Installer.SentGameFileStore, Discovery, Settings, Installer.EventBus);
    }

    public ModInstallerFixture Installer { get; } = new ModInstallerFixture();

    public FakeModServer ModServer { get; } = new FakeModServer();

    public FoundApiDiscovery Discovery { get; } = new FoundApiDiscovery();

    public InMemorySettingsStore Settings { get; } = new InMemorySettingsStore();

    public GameFileScanner Scanner { get; }

    public GameFileSender Sender { get; }

    public GameFileImportService Service { get; }

    public static DiscoveredApi Api => new DiscoveredApi("Test mod server", FakeModServer.BaseUri);

    /// <summary>
    /// Puts a file into the game's AssetBundles tree, as copying it in by hand does.
    /// </summary>
    public void PutInGame(string targetPath, byte[] content, DateTimeOffset? lastWriteTime = null) =>
        Installer.GameFiles.SetFile($"{AzurLaneGamePaths.GameFilesPath}/{targetPath}", content, lastWriteTime);

    public async ValueTask DisposeAsync()
    {
        _client.Dispose();
        await Installer.DisposeAsync();
    }

    /// <summary>
    /// A discovery that found the mod server in memory, unless the test says it found none.
    /// </summary>
    internal sealed class FoundApiDiscovery : IApiDiscovery
    {
        public bool HasFound { get; set; } = true;

        public ApiDiscoveryState State => HasFound ? ApiDiscoveryState.Found : ApiDiscoveryState.NotFound;

        public DiscoveredApi? Api => HasFound ? GameFileImportFixture.Api : null;

        public DiscoveredApi? AnsweringApi => Api;

        public Task CheckConnectionAsync() =>
            Task.CompletedTask;
    }
}
