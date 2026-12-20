using System.Net;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.MobileApp.ModSync.Tests.Support;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Settings;

namespace AzurLaneModManager.MobileApp.ModSync.Tests;

/// <summary>
/// When the library was last synced: remembered for the app's next start, and only changed by a sync that ran to its end.
/// </summary>
public sealed class LastSyncTests
{
    private static readonly DateTimeOffset FirstSyncTime = new DateTimeOffset(2026, 12, 18, 8, 41, 30, TimeSpan.Zero);
    private static readonly DateTimeOffset SecondSyncTime = new DateTimeOffset(2026, 12, 20, 17, 5, 0, TimeSpan.Zero);

    [Fact]
    public async Task APhoneThatNeverSyncedHasNoLastSync()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();

        Assert.Null(fixture.ModSyncService.LastSyncTime);
    }

    [Fact]
    public async Task TheLastSyncIsStillKnownAfterARestart()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        await fixture.AddModOnApiAsync(TestMod.Factory.Create("Mod"));
        fixture.Clock.UtcNow = FirstSyncTime;
        SyncAssert.Synced(await fixture.SyncAsync());

        ModSyncService restarted = fixture.CreateModSyncServiceOfNextStart();

        Assert.Equal(ModSyncState.NotStarted, restarted.Status.State);
        Assert.Equal(FirstSyncTime, restarted.LastSyncTime);
    }

    [Fact]
    public async Task EachSyncReplacesTheLastOne()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        fixture.Clock.UtcNow = FirstSyncTime;
        await fixture.SyncAsync();

        fixture.Clock.UtcNow = SecondSyncTime;
        SyncAssert.Synced(await fixture.SyncAsync());

        Assert.Equal(SecondSyncTime, fixture.ModSyncService.LastSyncTime);
    }

    [Fact]
    public async Task ASyncThatMissedFilesCounts()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        Mod mod = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Mod", fileCount: 2));
        fixture.Handler.AnswerStatus(new GetModFileRequest(mod.Id, mod.Files[0].Id), HttpStatusCode.NotFound);
        fixture.Clock.UtcNow = FirstSyncTime;

        SyncAssert.FilesFailed(await fixture.SyncAsync());

        Assert.Equal(FirstSyncTime, fixture.ModSyncService.LastSyncTime);
    }

    [Fact]
    public async Task ASyncThatSkippedModsCounts()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        await fixture.AddModOnApiAsync(TestMod.Factory.Create("Mod"));
        fixture.Handler.ChangeModList(LeaveTheModsDirectory);
        fixture.Clock.UtcNow = FirstSyncTime;

        SyncAssert.ModsSkipped(await fixture.SyncAsync());

        Assert.Equal(FirstSyncTime, fixture.ModSyncService.LastSyncTime);

        static void LeaveTheModsDirectory(List<Mod> mods) =>
            mods.Single().Files[0].TargetPath = "AssetBundles/../../outside";
    }

    [Fact]
    public async Task AFailedSyncKeepsTheLastOne()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        fixture.Clock.UtcNow = FirstSyncTime;
        await fixture.SyncAsync();
        fixture.Clock.UtcNow = SecondSyncTime;
        fixture.Handler.AnswerStatus(new GetModsRequest(), HttpStatusCode.InternalServerError);

        SyncAssert.Failed(ModSyncFailure.ApiError, await fixture.SyncAsync());

        Assert.Equal(FirstSyncTime, fixture.ModSyncService.LastSyncTime);
    }

    [Fact]
    public async Task ASyncWithoutAFoundApiKeepsTheLastOne()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        fixture.Clock.UtcNow = FirstSyncTime;
        await fixture.SyncAsync();
        fixture.Clock.UtcNow = SecondSyncTime;
        fixture.Discovery.State = ApiDiscoveryState.NotFound;
        fixture.Discovery.Api = null;

        SyncAssert.Failed(ModSyncFailure.NoApiFound, await fixture.SyncAsync());

        Assert.Equal(FirstSyncTime, fixture.ModSyncService.LastSyncTime);
    }

    [Fact]
    public async Task ASavedTimeThatCannotBeReadCountsAsNone()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        fixture.SettingsStore.Write(Setting.LastSyncTime, "yesterday");

        Assert.Null(fixture.ModSyncService.LastSyncTime);
    }
}
