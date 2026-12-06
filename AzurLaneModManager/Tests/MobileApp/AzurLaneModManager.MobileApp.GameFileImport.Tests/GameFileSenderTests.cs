using System.Security.Cryptography;
using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.MobileApp.GameFileImport.Tests.Support;
using AzurLaneModManager.Mods.Install;

namespace AzurLaneModManager.MobileApp.GameFileImport.Tests;

/// <summary>
/// Sending the modded files to the mod server, file by file; a file counts as sent only when the mod server stored exactly that.
/// </summary>
public sealed class GameFileSenderTests
{
    private const string FirstPath = "AssetBundles/painting/first";
    private const string SecondPath = "AssetBundles/painting/second";
    private const string RwLayerPath = "AssetBundles/painting/test_ship_rw_tex";
    private const string PlainLayerPath = "AssetBundles/painting/test_ship_tex";
    private const string LayoutPath = "AssetBundles/painting/test_ship";
    private const string LayoutWithoutBackgroundPath = "AssetBundles/painting/test_ship_n";
    private const string OtherLayoutPath = "AssetBundles/painting/other_ship";
    private static readonly byte[] FirstContent = [1, 1, 1];
    private static readonly byte[] SecondContent = [2, 2, 2, 2];
    private static readonly byte[] LayoutContent = [7, 7];
    private static readonly DateTimeOffset WrittenAt = new DateTimeOffset(2026, 11, 30, 18, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task SendsEveryFileAndRemembersThem()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        IReadOnlyList<UnknownGameFile> files = PutFilesInGame(fixture);

        GameFileSendResult result = await fixture.Sender.SendAsync(GameFileImportFixture.Api, files, TestContext.Current.CancellationToken);

        Assert.Equal(GameFileSendOutcome.Sent, result.Outcome);
        Assert.Equal([FirstPath, SecondPath], result.SentPaths);
        Assert.Equal(0, result.FailedCount);
        Assert.Equal(FirstContent, fixture.ModServer.Files[FirstPath]);
        Assert.Equal(SecondContent, fixture.ModServer.Files[SecondPath]);
        IReadOnlyList<SentGameFile> sent = await fixture.Installer.SentGameFileStore.GetSentFilesAsync(TestContext.Current.CancellationToken);
        SentGameFile first = sent.Single(file => file.TargetPath == FirstPath);
        Assert.Equal(FirstContent.Length, first.ContentLength);
        Assert.Equal(WrittenAt.UtcDateTime, first.LastWriteTimeUtc);
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(FirstContent)), first.ContentHash);
    }

    [Fact]
    public async Task AFileTheModServerStoredDifferentlyIsNotRemembered()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        IReadOnlyList<UnknownGameFile> files = PutFilesInGame(fixture);
        fixture.ModServer.AnswerWithOtherHash(FirstPath);

        GameFileSendResult result = await fixture.Sender.SendAsync(GameFileImportFixture.Api, files, TestContext.Current.CancellationToken);

        Assert.Equal(GameFileSendOutcome.Sent, result.Outcome);
        Assert.Equal([SecondPath], result.SentPaths);
        Assert.Equal(1, result.FailedCount);
        Assert.Equal(SecondPath, Assert.Single(await fixture.Installer.SentGameFileStore.GetSentFilesAsync(TestContext.Current.CancellationToken)).TargetPath);
    }

    [Fact]
    public async Task AFileTheModServerRefusesIsCountedAndTheOthersAreSent()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        IReadOnlyList<UnknownGameFile> files = PutFilesInGame(fixture);
        fixture.ModServer.Refuse(FirstPath);

        GameFileSendResult result = await fixture.Sender.SendAsync(GameFileImportFixture.Api, files, TestContext.Current.CancellationToken);

        Assert.Equal([SecondPath], result.SentPaths);
        Assert.Equal(1, result.FailedCount);
    }

    [Fact]
    public async Task AFileGoneFromTheGameIsCountedAndTheOthersAreSent()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        IReadOnlyList<UnknownGameFile> files = PutFilesInGame(fixture);
        fixture.Installer.GameFiles.RemoveFile($"{AzurLaneGamePaths.GameFilesPath}/{FirstPath}");

        GameFileSendResult result = await fixture.Sender.SendAsync(GameFileImportFixture.Api, files, TestContext.Current.CancellationToken);

        Assert.Equal(GameFileSendOutcome.Sent, result.Outcome);
        Assert.Equal([SecondPath], result.SentPaths);
        Assert.Equal(1, result.FailedCount);
    }

    [Fact]
    public async Task ADroppedConnectionStopsTheSendingAndKeepsWhatArrived()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        IReadOnlyList<UnknownGameFile> files = PutFilesInGame(fixture);
        fixture.ModServer.DropConnectionAt(SecondPath);

        GameFileSendResult result = await fixture.Sender.SendAsync(GameFileImportFixture.Api, files, TestContext.Current.CancellationToken);

        Assert.Equal(GameFileSendOutcome.ModServerUnreachable, result.Outcome);
        Assert.Equal([FirstPath], result.SentPaths);
        Assert.Equal(FirstPath, Assert.Single(await fixture.Installer.SentGameFileStore.GetSentFilesAsync(TestContext.Current.CancellationToken)).TargetPath);
    }

    [Fact]
    public async Task LosingTheGameFilesStopsTheSending()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        IReadOnlyList<UnknownGameFile> files = PutFilesInGame(fixture);
        fixture.ModServer.FileArriving = _ => fixture.Installer.GameFiles.IsUnavailable = true;

        GameFileSendResult result = await fixture.Sender.SendAsync(GameFileImportFixture.Api, files, TestContext.Current.CancellationToken);

        Assert.Equal(GameFileSendOutcome.GameFilesUnreachable, result.Outcome);
        Assert.Equal([FirstPath], result.SentPaths);
    }

    [Fact]
    public async Task NothingIsSentWhenTheFilesDoNotFitOnTheModServer()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        IReadOnlyList<UnknownGameFile> files = PutFilesInGame(fixture);
        fixture.ModServer.FreeBytes = 100;

        GameFileSendResult result = await fixture.Sender.SendAsync(GameFileImportFixture.Api, files, TestContext.Current.CancellationToken);

        Assert.Equal(GameFileSendOutcome.NoRoom, result.Outcome);
        Assert.Empty(fixture.ModServer.Files);
    }

    [Fact]
    public async Task AModServerThatCannotTellItsSpaceTakesTheFiles()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        IReadOnlyList<UnknownGameFile> files = PutFilesInGame(fixture);
        fixture.ModServer.FreeBytes = null;

        GameFileSendResult result = await fixture.Sender.SendAsync(GameFileImportFixture.Api, files, TestContext.Current.CancellationToken);

        Assert.Equal(2, result.SentPaths.Count);
    }

    // The game's own layout files of a modded painting go with its first layer, marked as reference files: no part of a mod, and never remembered as sent
    //  (user, 2026-12-01).
    [Fact]
    public async Task SendsThePaintingsReferenceFilesWithItsFirstLayerWithoutRememberingThem()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        (IReadOnlyList<UnknownGameFile> layers, IReadOnlyList<ReferenceGameFile> references) = PutLayersAndReferencesInGame(fixture);
        List<string> arrivals = [];
        fixture.ModServer.FileArriving = arrivals.Add;
        fixture.ModServer.ReferenceArriving = path => arrivals.Add($"reference {path}");

        GameFileSendResult result = await fixture.Sender.SendAsync(GameFileImportFixture.Api, layers, references, TestContext.Current.CancellationToken);

        Assert.Equal(GameFileSendOutcome.Sent, result.Outcome);
        Assert.Equal([RwLayerPath, PlainLayerPath], result.SentPaths);
        Assert.Equal(0, result.FailedCount);
        Assert.Equal([RwLayerPath, $"reference {LayoutPath}", $"reference {LayoutWithoutBackgroundPath}", PlainLayerPath], arrivals);
        Assert.Equal(LayoutContent, fixture.ModServer.References[LayoutPath]);
        Assert.False(fixture.ModServer.Files.ContainsKey(LayoutPath));
        IReadOnlyList<SentGameFile> sent = await fixture.Installer.SentGameFileStore.GetSentFilesAsync(TestContext.Current.CancellationToken);
        Assert.Equal([RwLayerPath, PlainLayerPath], sent.Select(file => file.TargetPath).Order(StringComparer.Ordinal));
    }

    // That painting's preview then shows a layer alone, as without the reference.
    [Fact]
    public async Task AReferenceFileThatFailsCountsForNothing()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        (IReadOnlyList<UnknownGameFile> layers, IReadOnlyList<ReferenceGameFile> references) = PutLayersAndReferencesInGame(fixture);
        fixture.ModServer.Refuse(LayoutPath);

        GameFileSendResult result = await fixture.Sender.SendAsync(GameFileImportFixture.Api, layers, references, TestContext.Current.CancellationToken);

        Assert.Equal(GameFileSendOutcome.Sent, result.Outcome);
        Assert.Equal(2, result.SentPaths.Count);
        Assert.Equal(0, result.FailedCount);
        Assert.Equal([LayoutWithoutBackgroundPath], fixture.ModServer.References.Keys);
    }

    [Fact]
    public async Task TheReferenceFilesOfAPaintingWhoseLayersWereNotSentAreNotSent()
    {
        await using GameFileImportFixture fixture = new GameFileImportFixture();
        (IReadOnlyList<UnknownGameFile> layers, IReadOnlyList<ReferenceGameFile> references) = PutLayersAndReferencesInGame(fixture);
        fixture.ModServer.Refuse(RwLayerPath);
        fixture.ModServer.Refuse(PlainLayerPath);

        GameFileSendResult result = await fixture.Sender.SendAsync(GameFileImportFixture.Api, layers, references, TestContext.Current.CancellationToken);

        Assert.Equal(2, result.FailedCount);
        Assert.Empty(fixture.ModServer.References);
    }

    private static (IReadOnlyList<UnknownGameFile> Layers, IReadOnlyList<ReferenceGameFile> References) PutLayersAndReferencesInGame(GameFileImportFixture fixture)
    {
        fixture.PutInGame(RwLayerPath, FirstContent, WrittenAt);
        fixture.PutInGame(PlainLayerPath, SecondContent, WrittenAt);
        fixture.PutInGame(LayoutPath, LayoutContent);
        fixture.PutInGame(LayoutWithoutBackgroundPath, LayoutContent);
        fixture.PutInGame(OtherLayoutPath, LayoutContent);

        IReadOnlyList<UnknownGameFile> layers =
        [
            new UnknownGameFile(RwLayerPath, FirstContent.Length, WrittenAt, UnknownGameFileReason.OtherSize),
            new UnknownGameFile(PlainLayerPath, SecondContent.Length, WrittenAt, UnknownGameFileReason.OtherSize)
        ];
        IReadOnlyList<ReferenceGameFile> references =
        [
            new ReferenceGameFile(LayoutPath, LayoutContent.Length),
            new ReferenceGameFile(LayoutWithoutBackgroundPath, LayoutContent.Length),
            new ReferenceGameFile(OtherLayoutPath, LayoutContent.Length)
        ];

        return (layers, references);
    }

    private static IReadOnlyList<UnknownGameFile> PutFilesInGame(GameFileImportFixture fixture)
    {
        fixture.PutInGame(FirstPath, FirstContent, WrittenAt);
        fixture.PutInGame(SecondPath, SecondContent, WrittenAt);

        return
        [
            new UnknownGameFile(FirstPath, FirstContent.Length, WrittenAt, UnknownGameFileReason.NotListed),
            new UnknownGameFile(SecondPath, SecondContent.Length, WrittenAt, UnknownGameFileReason.NotListed)
        ];
    }
}
