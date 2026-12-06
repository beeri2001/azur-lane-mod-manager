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

    private static void PutModdedFileInGame(GameFileImportFixture fixture)
    {
        fixture.Installer.SetGameHashList([(ModdedPath, OwnContent)]);
        fixture.PutInGame(ModdedPath, ModdedContent);
    }
}
