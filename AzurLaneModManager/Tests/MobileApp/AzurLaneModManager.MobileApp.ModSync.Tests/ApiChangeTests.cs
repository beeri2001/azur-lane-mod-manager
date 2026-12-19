using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests.ModGroups;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.MobileApp.ModSync.Tests.Support;
using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Install;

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
        Assert.False(Directory.Exists(fixture.LocalModStorage.GetModDirectory(removed)));
        Assert.True(fixture.HasAllFilesOnPhone(kept));
        Assert.Equal([removed.Id], fixture.CatalogChanges[^1].RemovedMods.Select(mod => mod.Id));
    }

    [Theory]
    [InlineData(ModInstallStatus.Installed)]
    [InlineData(ModInstallStatus.BrokenInstall)]
    public async Task AnInstalledModRemovedOnTheApiStaysOnThePhoneMarkedAsDeleted(ModInstallStatus installStatus)
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        Mod removed = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Removed", preview: TestMod.PngImage));
        await fixture.SyncAsync();
        await fixture.PhoneCatalog.SetInstallStateAsync(removed.Id, installStatus, TestContext.Current.CancellationToken);
        await fixture.RemoveModOnApiAsync(removed);

        ModSyncStatus status = await fixture.SyncAsync();

        SyncAssert.Counts(SyncAssert.Synced(status), modCount: 0, addedModCount: 0, changedModCount: 1, removedModCount: 0, downloadedFileCount: 0, failedFileCount: 0);
        Mod phoneMod = Assert.Single(await fixture.GetPhoneModsAsync());
        Assert.Equal(removed.Id, phoneMod.Id);
        Assert.NotNull(phoneMod.InstallState);
        Assert.Equal(installStatus, phoneMod.InstallState.Status);
        Assert.True(phoneMod.InstallState.IsDeletedOnModServer);
        Assert.True(fixture.HasAllFilesOnPhone(removed));
        Assert.NotNull(fixture.LocalModStorage.FindPreview(removed));
        Assert.Equal([removed.Id], fixture.CatalogChanges[^1].ChangedMods.Select(mod => mod.Id));
        Assert.Empty(fixture.CatalogChanges[^1].RemovedMods);
    }

    [Fact]
    public async Task AModMarkedAsDeletedIsNotReportedAgainByTheNextSync()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        Mod removed = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Removed"));
        await fixture.SyncAsync();
        await fixture.PhoneCatalog.SetInstallStateAsync(removed.Id, ModInstallStatus.NoLongerApplied, TestContext.Current.CancellationToken);
        await fixture.RemoveModOnApiAsync(removed);
        await fixture.SyncAsync();

        ModSyncStatus status = await fixture.SyncAsync();

        SyncAssert.Counts(SyncAssert.Synced(status), modCount: 0, addedModCount: 0, changedModCount: 0, removedModCount: 0, downloadedFileCount: 0, failedFileCount: 0);
        Mod phoneMod = Assert.Single(await fixture.GetPhoneModsAsync());
        Assert.True(phoneMod.InstallState?.IsDeletedOnModServer);
        Assert.Empty(fixture.CatalogChanges[^1].ChangedMods);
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
        Assert.False(Directory.Exists(fixture.LocalModStorage.GetModDirectory(mod)));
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
        string? preview = fixture.LocalModStorage.FindPreview(mod);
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
        Assert.Null(fixture.LocalModStorage.FindPreview(mod));
        Assert.True(fixture.HasAllFilesOnPhone(mod));
    }

    [Fact]
    public async Task ACardImageIsDownloadedAndReplacedWithItsMod()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        Mod mod = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Mod", preview: TestMod.PngImage, cardImage: TestMod.JpegImage));
        await fixture.SyncAsync();
        string? firstCardImage = fixture.LocalModStorage.FindCardImage(mod);
        byte[] firstContent = firstCardImage is null ? [] : File.ReadAllBytes(firstCardImage);
        await fixture.SetCardImageOnApiAsync(mod, TestMod.PngImage);

        ModSyncStatus status = await fixture.SyncAsync();

        Assert.Equal(TestMod.JpegImage, firstContent);
        // The changed mod's preview is fetched again with its card image.
        SyncAssert.Counts(SyncAssert.Synced(status), modCount: 1, addedModCount: 0, changedModCount: 1, removedModCount: 0, downloadedFileCount: 2, failedFileCount: 0);
        string? cardImage = fixture.LocalModStorage.FindCardImage(mod);
        Assert.NotNull(cardImage);
        Assert.Equal(TestMod.PngImage, File.ReadAllBytes(cardImage));
    }

    [Fact]
    public async Task ARemovedCardImageIsGoneFromThePhone()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        Mod mod = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Mod", preview: TestMod.PngImage, cardImage: TestMod.JpegImage));
        await fixture.SyncAsync();
        await fixture.SetCardImageOnApiAsync(mod, null);

        await fixture.SyncAsync();

        Assert.Null(fixture.LocalModStorage.FindCardImage(mod));
        Assert.NotNull(fixture.LocalModStorage.FindPreview(mod));
    }

    // The file and preview requests since the given point; the mod list and the mod groups are asked for on every sync.
    private static List<string> DownloadsSince(ModSyncFixture fixture, int requestCount)
    {
        string modListPath = new GetModsRequest().Path;
        string modGroupsPath = new GetModGroupsRequest().Path;

        IEnumerable<string> query =
            from path in fixture.Handler.RequestedPaths.Skip(requestCount)
            where path != modListPath
            where path != modGroupsPath
            select path;

        return query.ToList();
    }
}
