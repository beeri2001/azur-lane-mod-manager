using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.MobileApp.ModSync.Tests.Support;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.MobileApp.ModSync.Tests;

public sealed class OneSyncAtATimeTests
{
    [Fact]
    public async Task ASecondSyncWhileOneRunsReturnsAtOnceWithoutFetchingAnything()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        Mod mod = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Mod"));
        string modListPath = new GetModsRequest().Path;
        FaultInjectingHandler.RequestHold hold = fixture.Handler.HoldNext(new GetModsRequest());

        Task<ModSyncStatus> firstSync = fixture.SyncAsync();
        await hold.Reached;
        await fixture.ModSyncService.SyncAsync();
        int modListRequestCount = fixture.Handler.RequestedPaths.Count(path => path == modListPath);
        ModSyncState stateWhileHeld = fixture.ModSyncService.Status.State;
        hold.Release();
        ModSyncStatus firstStatus = await firstSync;

        Assert.Equal(1, modListRequestCount);
        Assert.Equal(ModSyncState.Syncing, stateWhileHeld);
        SyncAssert.Synced(firstStatus);
        Assert.True(fixture.HasAllFilesOnPhone(mod));
    }
}
