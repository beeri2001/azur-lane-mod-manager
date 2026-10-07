using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.Core.Discovery;
using AzurLaneModManager.Core.Events;
using AzurLaneModManager.Core.Mods;
using AzurLaneModManager.Core.Requests;
using AzurLaneModManager.MobileApp.ModSync.Tests.Support;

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
        string? preview = fixture.LocalModStorageService.FindPreview(withPreview);
        Assert.NotNull(preview);
        Assert.Equal(TestMod.PngImage, File.ReadAllBytes(preview));
        Assert.Null(fixture.LocalModStorageService.FindPreview(withoutPreview));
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
        Assert.Equal([new GetModsRequest().Path], fixture.Handler.RequestedPaths.Skip(requestCountBefore));
    }

    [Fact]
    public async Task TheProgressGoesUpToTheNumberOfFilesAndNeverPastIt()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        await fixture.AddModOnApiAsync(TestMod.Factory.Create("Mod", fileCount: 3, preview: TestMod.PngImage));

        await fixture.SyncAsync();

        // The downloads run in parallel, so the statuses may arrive in any order.
        IEnumerable<ModSyncStatus> query =
            from status in fixture.Statuses
            where status.FinishedFileCount > 0
            orderby status.FinishedFileCount
            select status;

        List<ModSyncStatus> progress = query.ToList();
        Assert.All(progress, status => Assert.Equal(ModSyncState.Syncing, status.State));
        Assert.All(progress, status => Assert.Equal(4, status.FileCount));
        Assert.Equal([1, 2, 3, 4], progress.Select(status => status.FinishedFileCount));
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
}
