using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.Core.Mods;
using AzurLaneModManager.MobileApp.ModSync.Tests.Support;

namespace AzurLaneModManager.MobileApp.ModSync.Tests;

/// <summary>
/// A file on the phone that is not what the catalog says is downloaded again, even when the mod did not change.
/// </summary>
public sealed class PhoneFileTests
{
    [Fact]
    public async Task AFileDeletedByHandIsDownloadedAgain()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        Mod mod = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Mod", fileCount: 2));
        await fixture.SyncAsync();
        File.Delete(fixture.GetPhoneFilePath(mod, mod.Files[0]));

        ModSyncStatus status = await fixture.SyncAsync();

        SyncAssert.Counts(SyncAssert.Synced(status), modCount: 1, addedModCount: 0, changedModCount: 0, removedModCount: 0, downloadedFileCount: 1, failedFileCount: 0);
        Assert.True(fixture.HasAllFilesOnPhone(mod));
    }

    [Fact]
    public async Task AFileWithTheWrongSizeIsDownloadedAgain()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        Mod mod = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Mod", fileCount: 2));
        await fixture.SyncAsync();
        File.AppendAllBytes(fixture.GetPhoneFilePath(mod, mod.Files[0]), [1, 2, 3]);

        ModSyncStatus status = await fixture.SyncAsync();

        SyncAssert.Counts(SyncAssert.Synced(status), modCount: 1, addedModCount: 0, changedModCount: 0, removedModCount: 0, downloadedFileCount: 1, failedFileCount: 0);
        Assert.True(fixture.HasAllFilesOnPhone(mod));
    }
}
