using System.Security.Cryptography;
using AzurLaneModManager.MobileApp.GameFileImport.Tests.Support;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Install;

namespace AzurLaneModManager.MobileApp.GameFileImport.Tests;

/// <summary>
/// The scan of the game's files for modded files no library mod has, by the game's hash lists.
/// </summary>
public sealed class GameFileScannerTests
{
    private const string ModdedPath = "AssetBundles/painting/modded";
    private const string OwnPath = "AssetBundles/painting/own";
    private const string UnlistedPath = "AssetBundles/shipyardicon/unlisted";
    private static readonly byte[] OwnContent = [1, 2, 3];
    private static readonly byte[] ModdedContent = [9, 9, 9, 9, 9];
    private static readonly DateTimeOffset WrittenAt = new DateTimeOffset(2026, 11, 30, 18, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task FindsTheFilesOfAnotherSizeAndTheFilesTheListsDoNotName()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        fixture.Installer.SetGameHashList([(ModdedPath, OwnContent), (OwnPath, OwnContent)]);
        fixture.PutInGame(ModdedPath, ModdedContent, WrittenAt);
        fixture.PutInGame(OwnPath, OwnContent);
        fixture.PutInGame(UnlistedPath, [4, 4, 4, 4]);

        GameFileScanResult result = await fixture.Scanner.ScanAsync(TestContext.Current.CancellationToken);

        Assert.Equal(GameFileScanOutcome.Scanned, result.Outcome);
        Assert.Equal([ModdedPath, UnlistedPath], result.Files.Select(file => file.TargetPath).Order(StringComparer.Ordinal));
        UnknownGameFile modded = result.Files.Single(file => file.TargetPath == ModdedPath);
        Assert.Equal(UnknownGameFileReason.OtherSize, modded.Reason);
        Assert.Equal(ModdedContent.Length, modded.Length);
        Assert.Equal(WrittenAt, modded.LastWriteTime);
        Assert.Equal(UnknownGameFileReason.NotListed, result.Files.Single(file => file.TargetPath == UnlistedPath).Reason);
        Assert.Equal(2, result.NewFiles.Count);
    }

    [Fact]
    public async Task LeavesOutEmptyFilesAndTheFilesOfInstalledMods()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        Mod mod = await fixture.Installer.AddModAsync("Installed", [ModdedPath]);
        fixture.Installer.SetGameHashList([(ModdedPath, OwnContent)]);
        await fixture.Installer.InstallAsync(mod);
        fixture.PutInGame(UnlistedPath, []);

        GameFileScanResult result = await fixture.Scanner.ScanAsync(TestContext.Current.CancellationToken);

        Assert.Equal(GameFileScanOutcome.Scanned, result.Outcome);
        Assert.Empty(result.Files);
    }

    [Fact]
    public async Task ALibraryModInTheGameIsMarkedInstalledAndItsFilesAreLeftOut()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        Mod mod = await fixture.Installer.AddModAsync("Copied in", [ModdedPath]);
        fixture.Installer.SetGameHashList([(ModdedPath, OwnContent)]);
        fixture.Installer.PutInGame("Copied in", ModdedPath);

        GameFileScanResult result = await fixture.Scanner.ScanAsync(TestContext.Current.CancellationToken);

        Assert.Empty(result.Files);
        Assert.Equal(ModInstallStatus.Installed, await fixture.Installer.GetStatusAsync(mod));
    }

    [Fact]
    public async Task AFileSentBeforeIsFoundButNotNew()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        fixture.Installer.SetGameHashList([(ModdedPath, OwnContent)]);
        fixture.PutInGame(ModdedPath, ModdedContent, WrittenAt);
        await RememberSentAsync(fixture, ModdedPath, ModdedContent, WrittenAt);

        GameFileScanResult result = await fixture.Scanner.ScanAsync(TestContext.Current.CancellationToken);

        Assert.Single(result.Files);
        Assert.Empty(result.NewFiles);
    }

    [Fact]
    public async Task AFileSentBeforeThatChangedSizeIsNew()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        fixture.Installer.SetGameHashList([(ModdedPath, OwnContent)]);
        fixture.PutInGame(ModdedPath, ModdedContent, WrittenAt);
        await RememberSentAsync(fixture, ModdedPath, [7, 7, 7, 7], WrittenAt);

        GameFileScanResult result = await fixture.Scanner.ScanAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ModdedPath, Assert.Single(result.NewFiles).TargetPath);
    }

    [Fact]
    public async Task AFileSentBeforeWrittenAgainWithTheSameContentIsNotNewAndKeepsItsNewTime()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        DateTimeOffset writtenAgainAt = WrittenAt.AddHours(1);
        fixture.Installer.SetGameHashList([(ModdedPath, OwnContent)]);
        fixture.PutInGame(ModdedPath, ModdedContent, writtenAgainAt);
        await RememberSentAsync(fixture, ModdedPath, ModdedContent, WrittenAt);

        GameFileScanResult result = await fixture.Scanner.ScanAsync(TestContext.Current.CancellationToken);

        Assert.Empty(result.NewFiles);
        SentGameFile sent = Assert.Single(await fixture.Installer.SentGameFileStore.GetSentFilesAsync(TestContext.Current.CancellationToken));
        Assert.Equal(writtenAgainAt.UtcDateTime, sent.LastWriteTimeUtc);
    }

    [Fact]
    public async Task AFileSentBeforeWrittenAgainWithOtherContentOfTheSameSizeIsNew()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        fixture.Installer.SetGameHashList([(ModdedPath, OwnContent)]);
        fixture.PutInGame(ModdedPath, ModdedContent, WrittenAt.AddHours(1));
        await RememberSentAsync(fixture, ModdedPath, [8, 8, 8, 8, 8], WrittenAt);

        GameFileScanResult result = await fixture.Scanner.ScanAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ModdedPath, Assert.Single(result.NewFiles).TargetPath);
    }

    [Fact]
    public async Task AGameWithoutHashListsWasNeverStarted()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        fixture.PutInGame(ModdedPath, ModdedContent);

        GameFileScanResult result = await fixture.Scanner.ScanAsync(TestContext.Current.CancellationToken);

        Assert.Equal(GameFileScanOutcome.GameNeverStarted, result.Outcome);
        Assert.Empty(result.Files);
    }

    [Fact]
    public async Task SaysWhenTheGameFilesCannotBeReached()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        fixture.Installer.SetGameHashList([(ModdedPath, OwnContent)]);
        fixture.Installer.GameFiles.IsUnavailable = true;

        GameFileScanResult result = await fixture.Scanner.ScanAsync(TestContext.Current.CancellationToken);

        Assert.Equal(GameFileScanOutcome.GameFilesUnreachable, result.Outcome);
    }

    [Fact]
    public async Task SaysWhenTheGameIsNotInstalled()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        fixture.Installer.GameLauncher.IsInstalled = false;

        GameFileScanResult result = await fixture.Scanner.ScanAsync(TestContext.Current.CancellationToken);

        Assert.Equal(GameFileScanOutcome.GameNotInstalled, result.Outcome);
    }

    // Modded layers come without their layout file, which stays the game's own; the phone sends it with them as a reference for the preview (user, 2026-12-01).
    [Fact]
    public async Task CollectsTheGamesOwnLayoutFilesOfTheModdedLayersAsReferenceFiles()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        byte[] layout = [7, 7];
        fixture.Installer.SetGameHashList(
        [
            ("AssetBundles/painting/test_ship", layout),
            ("AssetBundles/painting/test_ship_n", layout),
            ("AssetBundles/painting/test_ship_rw_tex", OwnContent),
            ("AssetBundles/painting/other_ship", layout),
            ("AssetBundles/painting/other_ship_tex", OwnContent)
        ]);
        fixture.PutInGame("AssetBundles/painting/test_ship", layout);
        fixture.PutInGame("AssetBundles/painting/test_ship_n", layout);
        fixture.PutInGame("AssetBundles/painting/test_ship_rw_tex", ModdedContent);
        fixture.PutInGame("AssetBundles/painting/other_ship", layout);
        fixture.PutInGame("AssetBundles/painting/other_ship_tex", OwnContent);

        GameFileScanResult result = await fixture.Scanner.ScanAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["AssetBundles/painting/test_ship_rw_tex"], result.Files.Select(file => file.TargetPath));
        Assert.Equal(["AssetBundles/painting/test_ship", "AssetBundles/painting/test_ship_n"], result.ReferenceFiles.Select(file => file.TargetPath).Order(StringComparer.Ordinal));
        Assert.All(result.ReferenceFiles, file => Assert.Equal(layout.Length, file.Length));
    }

    // A layout file the mod changed is one of the modded files, and no reference; a modded file that is no layer has no layout.
    [Fact]
    public async Task AModdedLayoutFileIsNoReferenceFile()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        byte[] layout = [7, 7];
        fixture.Installer.SetGameHashList(
        [
            ("AssetBundles/painting/test_ship", layout),
            ("AssetBundles/painting/test_ship_tex", OwnContent),
            ("AssetBundles/painting/other_ship", layout),
            ("AssetBundles/shipyardicon/other_ship", OwnContent)
        ]);
        fixture.PutInGame("AssetBundles/painting/test_ship", ModdedContent);
        fixture.PutInGame("AssetBundles/painting/test_ship_tex", ModdedContent);
        fixture.PutInGame("AssetBundles/painting/other_ship", layout);
        fixture.PutInGame("AssetBundles/shipyardicon/other_ship", ModdedContent);

        GameFileScanResult result = await fixture.Scanner.ScanAsync(TestContext.Current.CancellationToken);

        Assert.Equal(3, result.Files.Count);
        Assert.Empty(result.ReferenceFiles);
    }

    private static Task RememberSentAsync(GameFileImportFixture fixture, string targetPath, byte[] content, DateTimeOffset lastWriteTime)
    {
        SentGameFile sent = new SentGameFile
        {
            TargetPath = targetPath,
            ContentLength = content.Length,
            LastWriteTimeUtc = lastWriteTime.UtcDateTime,
            ContentHash = Convert.ToHexStringLower(SHA256.HashData(content))
        };

        return fixture.Installer.SentGameFileStore.SaveAsync([sent], TestContext.Current.CancellationToken);
    }
}
