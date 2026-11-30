using System.Net;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.Databases;
using AzurLaneModManager.MobileApp.ModSync.Tests.Support;
using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods;
using Microsoft.Data.Sqlite;

namespace AzurLaneModManager.MobileApp.ModSync.Tests;

/// <summary>
/// A failing file costs only that file, and a failing sync says why and leaves the phone as it was.
/// </summary>
public sealed class FailureTests
{
    [Fact]
    public async Task AFileThatIsNotFoundFailsAloneAndTheNextSyncDownloadsIt()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        Mod mod = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Mod", fileCount: 3));
        ModFile missingFile = mod.Files[1];
        fixture.Handler.AnswerStatus(new GetModFileRequest(mod.Id, missingFile.Id), HttpStatusCode.NotFound);

        ModSyncStatus failedStatus = await fixture.SyncAsync();
        bool missingFileWasOnPhone = File.Exists(fixture.GetPhoneFilePath(mod, missingFile));
        fixture.Handler.ClearFaults();
        ModSyncStatus nextStatus = await fixture.SyncAsync();

        SyncAssert.Counts(SyncAssert.FilesFailed(failedStatus), modCount: 1, addedModCount: 1, changedModCount: 0, removedModCount: 0, downloadedFileCount: 2, failedFileCount: 1);
        Assert.False(missingFileWasOnPhone);
        SyncAssert.Counts(SyncAssert.Synced(nextStatus), modCount: 1, addedModCount: 0, changedModCount: 0, removedModCount: 0, downloadedFileCount: 1, failedFileCount: 0);
        Assert.True(fixture.HasAllFilesOnPhone(mod));
    }

    [Fact]
    public async Task AFileWithTheWrongHashIsNotKept()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        Mod mod = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Mod", fileCount: 2));
        ModFile corruptedFile = mod.Files[0];
        fixture.Handler.CorruptContent(new GetModFileRequest(mod.Id, corruptedFile.Id));

        ModSyncStatus status = await fixture.SyncAsync();

        SyncAssert.Counts(SyncAssert.FilesFailed(status), modCount: 1, addedModCount: 1, changedModCount: 0, removedModCount: 0, downloadedFileCount: 1, failedFileCount: 1);
        Assert.False(File.Exists(fixture.GetPhoneFilePath(mod, corruptedFile)));
        Assert.Empty(fixture.FindUnfinishedDownloads());
    }

    [Fact]
    public async Task ADownloadCutOffLeavesNothingAndTheNextSyncCompletesIt()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        Mod mod = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Mod", fileCount: 2));
        ModFile cutOffFile = mod.Files[1];
        fixture.Handler.CutOffContent(new GetModFileRequest(mod.Id, cutOffFile.Id));

        ModSyncStatus failedStatus = await fixture.SyncAsync();
        bool cutOffFileWasOnPhone = File.Exists(fixture.GetPhoneFilePath(mod, cutOffFile));
        IReadOnlyList<string> unfinishedDownloads = fixture.FindUnfinishedDownloads();
        fixture.Handler.ClearFaults();
        ModSyncStatus nextStatus = await fixture.SyncAsync();

        SyncAssert.Counts(SyncAssert.FilesFailed(failedStatus), modCount: 1, addedModCount: 1, changedModCount: 0, removedModCount: 0, downloadedFileCount: 1, failedFileCount: 1);
        Assert.False(cutOffFileWasOnPhone);
        Assert.Empty(unfinishedDownloads);
        SyncAssert.Synced(nextStatus);
        Assert.True(fixture.HasAllFilesOnPhone(mod));
    }

    [Theory]
    [InlineData(ConnectionFailurePlatform.Windows)]
    [InlineData(ConnectionFailurePlatform.Android)]
    public async Task AFileThatCannotBeReachedFailsAlone(ConnectionFailurePlatform platform)
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        Mod mod = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Mod", fileCount: 2));
        ModFile unreachableFile = mod.Files[0];
        fixture.Handler.MakeUnreachable(new GetModFileRequest(mod.Id, unreachableFile.Id), platform);

        ModSyncStatus status = await fixture.SyncAsync();

        SyncAssert.Counts(SyncAssert.FilesFailed(status), modCount: 1, addedModCount: 1, changedModCount: 0, removedModCount: 0, downloadedFileCount: 1, failedFileCount: 1);
        Assert.False(File.Exists(fixture.GetPhoneFilePath(mod, unreachableFile)));
    }

    [Theory]
    [InlineData(ConnectionFailurePlatform.Windows)]
    [InlineData(ConnectionFailurePlatform.Android)]
    public async Task AnUnreachableApiLeavesTheCatalogAndTheFilesAsTheyWere(ConnectionFailurePlatform platform)
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        Mod synced = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Synced"));
        await fixture.SyncAsync();
        Mod notSynced = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Not synced"));
        fixture.Handler.MakeUnreachable(new GetModsRequest(), platform);

        ModSyncStatus status = await fixture.SyncAsync();

        SyncAssert.Failed(ModSyncFailure.ApiUnreachable, status);
        Mod phoneMod = Assert.Single(await fixture.GetPhoneModsAsync());
        Assert.Equal(synced.Id, phoneMod.Id);
        Assert.True(fixture.HasAllFilesOnPhone(synced));
        Assert.False(Directory.Exists(fixture.LocalModStorage.GetModDirectory(notSynced)));
    }

    [Fact]
    public async Task AnErrorStatusForTheModListIsAnApiError()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        await fixture.AddModOnApiAsync(TestMod.Factory.Create("Mod"));
        fixture.Handler.AnswerStatus(new GetModsRequest(), HttpStatusCode.InternalServerError);

        ModSyncStatus status = await fixture.SyncAsync();

        SyncAssert.Failed(ModSyncFailure.ApiError, status);
        Assert.Empty(await fixture.GetPhoneModsAsync());
    }

    // The Api answers so for every catalog route when it refuses its catalog.
    [Fact]
    public async Task AnUnavailableModListMeansTheApiCannotOpenItsCatalog()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        await fixture.AddModOnApiAsync(TestMod.Factory.Create("Mod"));
        fixture.Handler.AnswerStatus(new GetModsRequest(), HttpStatusCode.ServiceUnavailable);

        ModSyncStatus status = await fixture.SyncAsync();

        SyncAssert.Failed(ModSyncFailure.ApiCatalogUnavailable, status);
        Assert.Empty(await fixture.GetPhoneModsAsync());
    }

    // The phone's catalog holds its install state, which exists nowhere else, so a catalog it refuses is left as it is.
    [Fact]
    public async Task ARefusedPhoneCatalogFailsTheSyncAndIsLeftAsItIs()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await fixture.AddModOnApiAsync(TestMod.Factory.Create("Mod"));
        await using (SqliteConnection connection = new SqliteConnection($"Data Source={fixture.PhoneCatalogPath};Pooling=False"))
        {
            await connection.OpenAsync(cancellationToken);
            await using SqliteCommand command = connection.CreateCommand();
            command.CommandText = $"CREATE TABLE Other (Id TEXT); INSERT INTO Other VALUES ('kept'); PRAGMA application_id = {DatabaseSchemas.FailedUploads.ApplicationId};";
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        ModSyncStatus status = await fixture.SyncAsync();

        SyncAssert.Failed(ModSyncFailure.PhoneCatalogRefused, status);
        await using SqliteConnection checkConnection = new SqliteConnection($"Data Source={fixture.PhoneCatalogPath};Pooling=False");
        await checkConnection.OpenAsync(cancellationToken);
        await using SqliteCommand countCommand = checkConnection.CreateCommand();
        countCommand.CommandText = "SELECT COUNT(*) FROM Other";
        Assert.Equal(1L, await countCommand.ExecuteScalarAsync(cancellationToken));
    }

    [Fact]
    public async Task WithoutAFoundApiNothingIsRequested()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        await fixture.AddModOnApiAsync(TestMod.Factory.Create("Mod"));
        fixture.Discovery.State = ApiDiscoveryState.NotFound;
        fixture.Discovery.Api = null;

        ModSyncStatus status = await fixture.SyncAsync();

        SyncAssert.Failed(ModSyncFailure.NoApiFound, status);
        Assert.Empty(fixture.Handler.RequestedPaths);
    }

    [Fact]
    public async Task ANewModWithAPathThatLeavesItsDirectoryIsSkippedAndTheOtherModsSync()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        Mod validMod = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Valid mod"));
        Mod invalidMod = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Invalid mod"));
        fixture.Handler.ChangeModList(mods => LeaveTheModsDirectory(mods, invalidMod));

        ModSyncStatus status = await fixture.SyncAsync();

        ModSyncResult result = SyncAssert.ModsSkipped(status);
        SyncAssert.Counts(result, modCount: 1, addedModCount: 1, changedModCount: 0, removedModCount: 0, downloadedFileCount: 2, failedFileCount: 0);
        Assert.Equal(1, result.SkippedModCount);
        Assert.Equal([validMod.Id], (await fixture.GetPhoneModsAsync()).Select(mod => mod.Id));
        Assert.True(fixture.HasAllFilesOnPhone(validMod));
        Assert.False(Directory.Exists(fixture.LocalModStorage.GetModDirectory(invalidMod)));
        Assert.Empty(fixture.FindFilesOutsideModLibrary());
    }

    [Fact]
    public async Task AChangedModWithAPathThatLeavesItsDirectoryStaysAtItsLastVersion()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        Mod mod = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Mod"));
        await fixture.SyncAsync();
        Mod changed = await fixture.ChangeFileOnApiAsync(mod, mod.Files[0].TargetPath, [1, 2, 3, 4]);
        fixture.Handler.ChangeModList(mods => LeaveTheModsDirectory(mods, changed));

        ModSyncStatus status = await fixture.SyncAsync();

        ModSyncResult result = SyncAssert.ModsSkipped(status);
        SyncAssert.Counts(result, modCount: 0, addedModCount: 0, changedModCount: 0, removedModCount: 0, downloadedFileCount: 0, failedFileCount: 0);
        Assert.Equal(1, result.SkippedModCount);
        Mod phoneMod = Assert.Single(await fixture.GetPhoneModsAsync());
        Assert.Equal(mod.Revision, phoneMod.Revision);
        Assert.True(fixture.HasAllFilesOnPhone(mod));
        Assert.Empty(fixture.FindFilesOutsideModLibrary());
    }

    [Fact]
    public async Task ASkippedModIsReportedAlsoWhenFilesFailed()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        Mod validMod = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Valid mod"));
        Mod invalidMod = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Invalid mod"));
        fixture.Handler.ChangeModList(mods => LeaveTheModsDirectory(mods, invalidMod));
        fixture.Handler.AnswerStatus(new GetModFileRequest(validMod.Id, validMod.Files[0].Id), HttpStatusCode.NotFound);

        ModSyncStatus status = await fixture.SyncAsync();

        ModSyncResult result = SyncAssert.ModsSkipped(status);
        SyncAssert.Counts(result, modCount: 1, addedModCount: 1, changedModCount: 0, removedModCount: 0, downloadedFileCount: 1, failedFileCount: 1);
        Assert.Equal(1, result.SkippedModCount);
    }

    private static void LeaveTheModsDirectory(List<Mod> mods, Mod invalidMod) =>
        mods.Single(mod => mod.Id == invalidMod.Id).Files[0].TargetPath = "AssetBundles/../../outside";
}
