using System.Net;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.ApiContract.Requests;
using AzurLaneModManager.MobileApp.ModSync.Tests.Support;
using AzurLaneModManager.Mods;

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
        Assert.False(Directory.Exists(fixture.LocalModStorageService.GetModDirectory(notSynced)));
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
    public async Task APathThatLeavesTheModsDirectoryIsAnInvalidAnswerAndNothingIsWrittenOutside()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        await fixture.AddModOnApiAsync(TestMod.Factory.Create("Mod"));
        fixture.Handler.ChangeModList(LeaveTheModsDirectory);

        ModSyncStatus status = await fixture.SyncAsync();

        SyncAssert.Failed(ModSyncFailure.InvalidAnswer, status);
        Assert.Empty(fixture.FindFilesOutsideModLibrary());

        static void LeaveTheModsDirectory(List<Mod> mods) =>
            mods[0].Files[0].TargetPath = "AssetBundles/../../outside";
    }
}
