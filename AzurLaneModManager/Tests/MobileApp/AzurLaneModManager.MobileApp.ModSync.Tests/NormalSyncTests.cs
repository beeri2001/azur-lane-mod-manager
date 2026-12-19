using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests.ModGroups;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.MobileApp.ModSync.Tests.Support;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Progress.Snapshots;
using AzurLaneModManager.Progress;

namespace AzurLaneModManager.MobileApp.ModSync.Tests;

public sealed class NormalSyncTests
{
    [Fact]
    public async Task TheFirstSyncCopiesTheCatalogAndEveryFileAndPreview()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        Mod withPreview = await fixture.AddModOnApiAsync(TestMod.Factory.Create("With preview", fileCount: 2, preview: TestMod.PngImage));
        Mod withoutPreview = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Without preview", fileCount: 3));

        ModSyncStatus status = await fixture.SyncAsync();

        SyncAssert.Counts(SyncAssert.Synced(status), modCount: 2, addedModCount: 2, changedModCount: 0, removedModCount: 0, downloadedFileCount: 6, failedFileCount: 0);
        await fixture.AssertPhoneCatalogMatchesApiAsync();
        Assert.True(fixture.HasAllFilesOnPhone(withPreview));
        Assert.True(fixture.HasAllFilesOnPhone(withoutPreview));
        string? preview = fixture.LocalModStorage.FindPreview(withPreview);
        Assert.NotNull(preview);
        Assert.Equal(TestMod.PngImage, File.ReadAllBytes(preview));
        Assert.Null(fixture.LocalModStorage.FindPreview(withoutPreview));
        Assert.Empty(fixture.HandlerFailures);
    }

    [Fact]
    public async Task TheFirstSyncReportsEveryModAsAdded()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        Mod first = await fixture.AddModOnApiAsync(TestMod.Factory.Create("First"));
        Mod second = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Second"));

        await fixture.SyncAsync();

        ModCatalogChanged catalogChange = Assert.Single(fixture.CatalogChanges);
        Assert.Equivalent(new[] { first.Id, second.Id }, catalogChange.AddedMods.Select(mod => mod.Id), strict: true);
        Assert.Empty(catalogChange.ChangedMods);
        Assert.Empty(catalogChange.RemovedMods);
    }

    [Fact]
    public async Task ASyncWithoutChangesDownloadsNothing()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        await fixture.AddModOnApiAsync(TestMod.Factory.Create("Mod", preview: TestMod.PngImage));
        await fixture.SyncAsync();
        int requestCountBefore = fixture.Handler.RequestedPaths.Count;

        ModSyncStatus status = await fixture.SyncAsync();

        SyncAssert.Counts(SyncAssert.Synced(status), modCount: 1, addedModCount: 0, changedModCount: 0, removedModCount: 0, downloadedFileCount: 0, failedFileCount: 0);
        Assert.Equal([new GetModsRequest().Path, new GetModGroupsRequest().Path], fixture.Handler.RequestedPaths.Skip(requestCountBefore));
    }

    [Fact]
    public async Task EveryDownloadIsPlannedBeforeTheFirstOneStarts()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        await fixture.AddModOnApiAsync(TestMod.Factory.Create("Mod", fileCount: 3, preview: TestMod.PngImage));

        SyncAssert.Synced(await fixture.SyncAsync());

        IReadOnlyList<ProgressSnapshot> snapshots = fixture.ProgressSnapshots;
        // The first snapshots are taken before the groups are added.
        IEnumerable<ProgressSnapshot> query =
            from snapshot in snapshots
            from downloads in snapshot.Groups
            where downloads.Kind is ModSyncProgressKind.Downloads
            where downloads.InProgressCount + downloads.DoneCount > 0
            select downloads;

        List<ProgressSnapshot> startedDownloads = query.ToList();
        Assert.NotEmpty(startedDownloads);
        // Three files and a preview, planned before any of them started.
        Assert.All(startedDownloads, downloads => Assert.Equal(4, downloads.TotalCount));
        Assert.All(startedDownloads, downloads => Assert.InRange(downloads.DoneCount, 0, downloads.TotalCount));
        // The snapshots are in the order of the changes, so the count only goes up (the parallel downloads may skip a value).
        IEnumerable<int> doneCountQuery =
            from downloads in startedDownloads
            select downloads.DoneCount;

        List<int> doneCounts = doneCountQuery.ToList();
        Assert.Equal(doneCounts.Order(), doneCounts);
        ProgressSnapshot last = snapshots[^1];
        Assert.Equal<Enum>([ModSyncProgressKind.ModList, ModSyncProgressKind.Catalog, ModSyncProgressKind.Downloads], last.Groups.Select(group => group.Kind));
        Assert.All(last.Groups, group => Assert.Equal(group.TotalCount, group.DoneCount));
        Assert.Empty(fixture.HandlerFailures);
    }

    [Fact]
    public async Task WhileTheModListIsFetchedTheWholePlanIsShownExceptTheDownloads()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        await fixture.AddModOnApiAsync(TestMod.Factory.Create("Mod"));
        FaultInjectingHandler.RequestHold hold = fixture.Handler.HoldNext(new GetModsRequest());

        Task<ModSyncStatus> sync = fixture.SyncAsync();
        await hold.Reached;
        IReadOnlyList<ProgressSnapshot> operationsWhileHeld = fixture.ProgressService.GetOperations();
        hold.Release();
        ModSyncStatus status = await sync;

        ProgressSnapshot syncOperation = Assert.Single(operationsWhileHeld);
        Assert.Equal(ModSyncProgressKind.Sync, syncOperation.Kind);
        ProgressSnapshot modList = GetGroup(syncOperation, ModSyncProgressKind.ModList);
        Assert.Equal(1, modList.TotalCount);
        Assert.Equal(1, modList.InProgressCount);
        Assert.Equal(0, modList.DoneCount);
        ProgressSnapshot catalog = GetGroup(syncOperation, ModSyncProgressKind.Catalog);
        Assert.Equal(1, catalog.TotalCount);
        Assert.Equal(0, catalog.DoneCount);
        Assert.Equal(0, GetGroup(syncOperation, ModSyncProgressKind.Downloads).TotalCount);
        SyncAssert.Synced(status);
    }

    [Fact]
    public async Task TheSyncsProgressEndsWithTheSync()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        await fixture.AddModOnApiAsync(TestMod.Factory.Create("Mod"));

        SyncAssert.Synced(await fixture.SyncAsync());

        IReadOnlyList<ProgressChanged> progressChanges = fixture.ProgressChanges;
        Assert.Empty(fixture.ProgressService.GetOperations());
        Assert.Single(progressChanges, progressChange => progressChange.HasEnded);
        Assert.True(progressChanges[^1].HasEnded);
    }

    [Fact]
    public async Task AFailedSyncsProgressEndsWithItToo()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        await fixture.AddModOnApiAsync(TestMod.Factory.Create("Mod"));
        fixture.Handler.MakeUnreachable(new GetModsRequest(), ConnectionFailurePlatform.Windows);

        SyncAssert.Failed(ModSyncFailure.ApiUnreachable, await fixture.SyncAsync());

        IReadOnlyList<ProgressChanged> progressChanges = fixture.ProgressChanges;
        Assert.Empty(fixture.ProgressService.GetOperations());
        Assert.Single(progressChanges, progressChange => progressChange.HasEnded);
        Assert.True(progressChanges[^1].HasEnded);
    }

    [Fact]
    public async Task WithoutAFoundApiNoProgressIsStarted()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        fixture.Discovery.State = ApiDiscoveryState.NotFound;
        fixture.Discovery.Api = null;

        SyncAssert.Failed(ModSyncFailure.NoApiFound, await fixture.SyncAsync());

        Assert.Empty(fixture.ProgressChanges);
        Assert.Empty(fixture.ProgressService.GetOperations());
    }

    [Fact]
    public async Task AFoundApiStartsASync()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        Mod mod = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Mod"));
        Task<ModSyncStatus> syncEnd = fixture.WatchForSyncEndAsync();

        fixture.EventBus.Publish(new ApiDiscoveryStateChanged(ApiDiscoveryState.Found, fixture.Discovery.Api));

        SyncAssert.Synced(await syncEnd);
        Assert.True(fixture.HasAllFilesOnPhone(mod));
        Assert.Empty(fixture.HandlerFailures);
    }

    [Fact]
    public async Task OtherDiscoveryStatesDoNotStartASync()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        await fixture.AddModOnApiAsync(TestMod.Factory.Create("Mod"));
        int requestCountBefore = fixture.Handler.RequestedPaths.Count;

        fixture.EventBus.Publish(new ApiDiscoveryStateChanged(ApiDiscoveryState.Searching, null));
        fixture.EventBus.Publish(new ApiDiscoveryStateChanged(ApiDiscoveryState.NotFound, null));

        Assert.Equal(requestCountBefore, fixture.Handler.RequestedPaths.Count);
        Assert.Equal(ModSyncState.NotStarted, fixture.ModSyncService.Status.State);
        Assert.Empty(fixture.Statuses);
    }

    private static ProgressSnapshot GetGroup(ProgressSnapshot operation, ModSyncProgressKind kind) =>
        Assert.Single(operation.Groups, group => group.Kind.Equals(kind));
}
