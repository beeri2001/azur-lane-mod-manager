using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests;
using AzurLaneModManager.MobileApp.ModSync.Tests.Support;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.MobileApp.ModSync.Tests;

/// <summary>
/// The phone follows what changed on the Api since its last sync.
/// </summary>
public sealed class ApiChangeTests
{
    [Fact]
    public async Task AnAddedModHasOnlyItsOwnFilesDownloaded()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        await fixture.AddModOnApiAsync(TestMod.Factory.Create("Synced before", preview: TestMod.PngImage));
        await fixture.SyncAsync();
        Mod added = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Added", fileCount: 3));
        int requestCountBefore = fixture.Handler.RequestedPaths.Count;

        ModSyncStatus status = await fixture.SyncAsync();

        SyncAssert.Counts(SyncAssert.Synced(status), modCount: 2, addedModCount: 1, changedModCount: 0, removedModCount: 0, downloadedFileCount: 3, failedFileCount: 0);
        Assert.All(DownloadsSince(fixture, requestCountBefore), path => Assert.StartsWith($"/mods/{added.Id}/", path));
        Assert.True(fixture.HasAllFilesOnPhone(added));
        await fixture.AssertPhoneCatalogMatchesApiAsync();
    }

    [Fact]
    public async Task ARemovedModLeavesTheCatalogAndItsDirectoryIsDeleted()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        Mod kept = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Kept"));
        Mod removed = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Removed", preview: TestMod.PngImage));
        await fixture.SyncAsync();
        await fixture.RemoveModOnApiAsync(removed);

        ModSyncStatus status = await fixture.SyncAsync();

        SyncAssert.Counts(SyncAssert.Synced(status), modCount: 1, addedModCount: 0, changedModCount: 0, removedModCount: 1, downloadedFileCount: 0, failedFileCount: 0);
        Mod phoneMod = Assert.Single(await fixture.GetPhoneModsAsync());
        Assert.Equal(kept.Id, phoneMod.Id);
        Assert.False(Directory.Exists(fixture.LocalModStorageService.GetModDirectory(removed)));
        Assert.True(fixture.HasAllFilesOnPhone(kept));
        Assert.Equal([removed.Id], fixture.CatalogChanges[^1].RemovedMods.Select(mod => mod.Id));
    }

    [Fact]
    public async Task AChangedModHasOnlyItsChangedFileDownloaded()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        Mod mod = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Mod", fileCount: 2));
        await fixture.SyncAsync();
        ModFile changedFile = mod.Files[0];
        ModFile unchangedFile = mod.Files[1];
        DateTime unchangedFileWrittenAt = File.GetLastWriteTimeUtc(fixture.GetPhoneFilePath(mod, unchangedFile));
        Mod changed = await fixture.ChangeFileOnApiAsync(mod, changedFile.TargetPath, [1, 2, 3, 4]);
        int requestCountBefore = fixture.Handler.RequestedPaths.Count;

        ModSyncStatus status = await fixture.SyncAsync();

        SyncAssert.Counts(SyncAssert.Synced(status), modCount: 1, addedModCount: 0, changedModCount: 1, removedModCount: 0, downloadedFileCount: 1, failedFileCount: 0);
        Assert.Equal([new GetModFileRequest(mod.Id, changedFile.Id).Path], DownloadsSince(fixture, requestCountBefore));
        Assert.True(fixture.HasAllFilesOnPhone(changed));
        Assert.Equal(unchangedFileWrittenAt, File.GetLastWriteTimeUtc(fixture.GetPhoneFilePath(changed, unchangedFile)));
        Assert.Equal([mod.Id], fixture.CatalogChanges[^1].ChangedMods.Select(changedMod => changedMod.Id));
        await fixture.AssertPhoneCatalogMatchesApiAsync();
    }

    [Fact]
    public async Task ARenamedModHasItsDirectoryRenamedWithoutDownloadingItsFilesAgain()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        Mod mod = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Old name", fileCount: 2));
        await fixture.SyncAsync();
        Mod renamed = await fixture.RenameOnApiAsync(mod, "New name");
        int requestCountBefore = fixture.Handler.RequestedPaths.Count;

        ModSyncStatus status = await fixture.SyncAsync();

        SyncAssert.Counts(SyncAssert.Synced(status), modCount: 1, addedModCount: 0, changedModCount: 1, removedModCount: 0, downloadedFileCount: 0, failedFileCount: 0);
        Assert.Empty(DownloadsSince(fixture, requestCountBefore));
        Assert.False(Directory.Exists(fixture.LocalModStorageService.GetModDirectory(mod)));
        Assert.True(fixture.HasAllFilesOnPhone(renamed));
        await fixture.AssertPhoneCatalogMatchesApiAsync();
    }

    [Fact]
    public async Task AChangedPreviewIsDownloaded()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        Mod mod = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Mod", preview: TestMod.PngImage));
        await fixture.SyncAsync();
        await fixture.ReplacePreviewOnApiAsync(mod, TestMod.JpegImage);

        ModSyncStatus status = await fixture.SyncAsync();

        SyncAssert.Counts(SyncAssert.Synced(status), modCount: 1, addedModCount: 0, changedModCount: 1, removedModCount: 0, downloadedFileCount: 1, failedFileCount: 0);
        string? preview = fixture.LocalModStorageService.FindPreview(mod);
        Assert.NotNull(preview);
        Assert.Equal(TestMod.JpegImage, File.ReadAllBytes(preview));
    }

    [Fact]
    public async Task ARemovedPreviewIsGoneFromThePhone()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        Mod mod = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Mod", preview: TestMod.PngImage));
        await fixture.SyncAsync();
        await fixture.RemovePreviewOnApiAsync(mod);

        ModSyncStatus status = await fixture.SyncAsync();

        SyncAssert.Counts(SyncAssert.Synced(status), modCount: 1, addedModCount: 0, changedModCount: 1, removedModCount: 0, downloadedFileCount: 0, failedFileCount: 0);
        Assert.Null(fixture.LocalModStorageService.FindPreview(mod));
        Assert.True(fixture.HasAllFilesOnPhone(mod));
    }

    // The file and preview requests since the given point; the mod list is asked for on every sync.
    private static List<string> DownloadsSince(ModSyncFixture fixture, int requestCount)
    {
        string modListPath = new GetModsRequest().Path;

        IEnumerable<string> query =
            from path in fixture.Handler.RequestedPaths.Skip(requestCount)
            where path != modListPath
            select path;

        return query.ToList();
    }
}
