using AzurLaneModManager.MobileApp.GameFileImport.Tests.Support;
using AzurLaneModManager.MobileApp.Tests.Support;
using AzurLaneModManager.Settings;

namespace AzurLaneModManager.MobileApp.GameFileImport.Tests;

/// <summary>
/// The import from Android as the app uses it: the first-start scan, the scan's result kept in memory, and sending its new files.
/// </summary>
public sealed class GameFileImportServiceTests
{
    private const string ModdedPath = "AssetBundles/painting/modded";
    private static readonly byte[] OwnContent = [1, 2, 3];
    private static readonly byte[] ModdedContent = [9, 9, 9, 9, 9];

    [Fact]
    public async Task TheFirstStartScanRunsOnlyUntilAScanRanToItsEnd()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        PutModdedFileInGame(fixture);

        GameFileScanResult? first = await fixture.Service.ScanIfNeverScannedAsync(TestContext.Current.CancellationToken);
        GameFileScanResult? second = await fixture.Service.ScanIfNeverScannedAsync(TestContext.Current.CancellationToken);

        Assert.NotNull(first);
        Assert.Equal(GameFileScanOutcome.Scanned, first.Outcome);
        Assert.Null(second);
        Assert.Same(first, fixture.Service.LastScan);
    }

    [Fact]
    public async Task AFirstStartScanThatCouldNotRunIsTriedAgain()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        PutModdedFileInGame(fixture);
        fixture.Installer.GameFiles.IsUnavailable = true;

        GameFileScanResult? first = await fixture.Service.ScanIfNeverScannedAsync(TestContext.Current.CancellationToken);
        fixture.Installer.GameFiles.IsUnavailable = false;
        GameFileScanResult? second = await fixture.Service.ScanIfNeverScannedAsync(TestContext.Current.CancellationToken);

        Assert.Equal(GameFileScanOutcome.GameFilesUnreachable, first?.Outcome);
        Assert.Equal(GameFileScanOutcome.Scanned, second?.Outcome);
        Assert.NotNull(fixture.Settings.Read(Setting.GameFilesScanned));
    }

    [Fact]
    public async Task TheSentFilesAreNoLongerNewInTheLastScan()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        PutModdedFileInGame(fixture);
        await fixture.Service.TryScanAsync(TestContext.Current.CancellationToken);

        GameFileSendResult? result = await fixture.Service.TrySendAsync(TestContext.Current.CancellationToken);

        Assert.Equal(GameFileSendOutcome.Sent, result?.Outcome);
        Assert.Same(result, fixture.Service.LastSend);
        Assert.Single(fixture.Service.LastScan!.Files);
        Assert.Empty(fixture.Service.LastScan.NewFiles);
    }

    [Fact]
    public async Task NothingIsSentWithoutAModServer()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        PutModdedFileInGame(fixture);
        fixture.Discovery.HasFound = false;
        await fixture.Service.TryScanAsync(TestContext.Current.CancellationToken);

        GameFileSendResult? result = await fixture.Service.TrySendAsync(TestContext.Current.CancellationToken);

        Assert.Equal(GameFileSendOutcome.NoModServer, result?.Outcome);
        Assert.Single(fixture.Service.LastScan!.NewFiles);
        Assert.Empty(fixture.ModServer.Files);
    }

    [Fact]
    public async Task ThereIsNothingToSendBeforeAScan()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();

        Assert.Null(await fixture.Service.TrySendAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ASecondScanDoesNotStartWhileOneRuns()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        PutModdedFileInGame(fixture);
        // Holding the read of the hash list holds the scan halfway.
        FakeGameFileSystem.OperationHold hold = fixture.Installer.GameFiles.HoldNextReadOf($"{AzurLaneFiles.AzurLaneGamePaths.GameFilesPath}/hashes.csv");
        Task<GameFileScanResult?> running = fixture.Service.TryScanAsync(TestContext.Current.CancellationToken);
        await hold.Reached.WaitAsync(TestContext.Current.CancellationToken);

        GameFileScanResult? second = await fixture.Service.TryScanAsync(TestContext.Current.CancellationToken);
        Assert.Equal(GameFileImportActivity.Scanning, fixture.Service.Activity);
        hold.Release();
        GameFileScanResult? first = await running;

        Assert.Null(second);
        Assert.NotNull(first);
        Assert.Equal(GameFileImportActivity.None, fixture.Service.Activity);
    }

    [Fact]
    public async Task TheSentFileCountIsKnownOnceLoadedAndFollowsTheSends()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        PutModdedFileInGame(fixture);
        int? beforeLoad = fixture.Service.SentFileCount;

        await fixture.Service.LoadSentFileCountAsync(TestContext.Current.CancellationToken);
        int? beforeSend = fixture.Service.SentFileCount;
        await fixture.Service.TryScanAsync(TestContext.Current.CancellationToken);
        await fixture.Service.TrySendAsync(TestContext.Current.CancellationToken);

        Assert.Null(beforeLoad);
        Assert.Equal(0, beforeSend);
        Assert.Equal(1, fixture.Service.SentFileCount);
    }

    [Fact]
    public async Task OfferingTheSentFilesAgainMakesThemNewInTheLastScan()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        PutModdedFileInGame(fixture);
        await fixture.Service.TryScanAsync(TestContext.Current.CancellationToken);
        await fixture.Service.TrySendAsync(TestContext.Current.CancellationToken);

        bool offered = await fixture.Service.TryOfferSentFilesAgainAsync(TestContext.Current.CancellationToken);

        Assert.True(offered);
        Assert.Single(fixture.Service.LastScan!.NewFiles);
        Assert.Null(fixture.Service.LastSend);
        Assert.Equal(0, fixture.Service.SentFileCount);
        Assert.Empty(await fixture.Installer.SentGameFileStore.GetSentFilesAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task WithoutAScanTheSentFilesAreOfferedAgainByTheNextScan()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        PutModdedFileInGame(fixture);
        await fixture.Service.TryScanAsync(TestContext.Current.CancellationToken);
        await fixture.Service.TrySendAsync(TestContext.Current.CancellationToken);
        // A service as after a restart of the app: it knows no scan, the store still knows what was sent.
        GameFileImportService restarted = new GameFileImportService(fixture.Scanner, fixture.Sender, fixture.Installer.SentGameFileStore, fixture.Discovery, fixture.Settings, fixture.Installer.EventBus);

        await restarted.TryOfferSentFilesAgainAsync(TestContext.Current.CancellationToken);
        GameFileScanResult? scan = await restarted.TryScanAsync(TestContext.Current.CancellationToken);

        Assert.Single(scan!.NewFiles);
    }

    [Fact]
    public async Task TheSentFilesAreNotOfferedAgainWhileAScanRuns()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        PutModdedFileInGame(fixture);
        await fixture.Service.TryScanAsync(TestContext.Current.CancellationToken);
        await fixture.Service.TrySendAsync(TestContext.Current.CancellationToken);
        FakeGameFileSystem.OperationHold hold = fixture.Installer.GameFiles.HoldNextReadOf($"{AzurLaneFiles.AzurLaneGamePaths.GameFilesPath}/hashes.csv");
        Task<GameFileScanResult?> running = fixture.Service.TryScanAsync(TestContext.Current.CancellationToken);
        await hold.Reached.WaitAsync(TestContext.Current.CancellationToken);

        bool offered = await fixture.Service.TryOfferSentFilesAgainAsync(TestContext.Current.CancellationToken);
        hold.Release();
        await running;

        Assert.False(offered);
        Assert.Single(await fixture.Installer.SentGameFileStore.GetSentFilesAsync(TestContext.Current.CancellationToken));
    }

    // The game's own layout of a modded layer goes with it, for the preview, and is offered with nothing (user, 2026-12-01).
    [Fact]
    public async Task SendingTheFoundLayersSendsTheGamesLayoutFilesWithThem()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        fixture.Installer.SetGameHashList([("AssetBundles/painting/test_ship", [7, 7]), ("AssetBundles/painting/test_ship_tex", OwnContent)]);
        fixture.PutInGame("AssetBundles/painting/test_ship", [7, 7]);
        fixture.PutInGame("AssetBundles/painting/test_ship_tex", ModdedContent);
        await fixture.Service.TryScanAsync(TestContext.Current.CancellationToken);

        GameFileSendResult? result = await fixture.Service.TrySendAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["AssetBundles/painting/test_ship_tex"], result?.SentPaths);
        Assert.Equal(["AssetBundles/painting/test_ship"], fixture.ModServer.References.Keys);
        Assert.Empty(fixture.Service.LastScan!.NewFiles);
    }

    private static void PutModdedFileInGame(GameFileImportFixture fixture)
    {
        fixture.Installer.SetGameHashList([(ModdedPath, OwnContent)]);
        fixture.PutInGame(ModdedPath, ModdedContent);
    }
}
