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
    private static readonly byte[] FirstContent = [1, 1, 1];
    private static readonly byte[] SecondContent = [2, 2, 2, 2];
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
