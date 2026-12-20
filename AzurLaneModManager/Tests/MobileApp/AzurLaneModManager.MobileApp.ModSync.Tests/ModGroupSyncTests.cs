using System.Net;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests.ModGroups;
using AzurLaneModManager.MobileApp.ModSync.Tests.Support;
using AzurLaneModManager.ModGroups;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.MobileApp.ModSync.Tests;

/// <summary>
/// The phone's copy of the mod groups follows the Api's.
/// </summary>
public sealed class ModGroupSyncTests
{
    [Fact]
    public async Task ASyncBringsTheFavouritesOver()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        Mod favourite = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Favourite"));
        Mod formerFavourite = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Former favourite"));
        Guid favouritesId = Assert.Single(await fixture.Api.GetModGroupsAsync()).Id;
        using HttpResponseMessage addResponse = await fixture.Api.SendAsync(new AddModsToGroupRequest(favouritesId, [formerFavourite.Id]));
        await fixture.SyncAsync();
        bool wasFavourite = fixture.ModGroupService.IsFavourite(formerFavourite.Id);
        using HttpResponseMessage removeResponse = await fixture.Api.SendAsync(new RemoveModFromGroupRequest(favouritesId, formerFavourite.Id));
        using HttpResponseMessage secondAddResponse = await fixture.Api.SendAsync(new AddModsToGroupRequest(favouritesId, [favourite.Id]));

        ModSyncStatus status = await fixture.SyncAsync();

        Assert.Equal(ModSyncState.Synced, status.State);
        Assert.True(wasFavourite);
        Assert.Equal(favourite.Id, Assert.Single(fixture.ModGroupService.Favourites!.Members).ModId);
    }

    [Fact]
    public async Task ModsAndTheirFilesSyncWhenOnlyTheGroupsCannotBeRead()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        Mod favourite = await fixture.AddModOnApiAsync(TestMod.Factory.Create("Favourite"));
        await fixture.SyncAsync();
        Guid favouritesId = fixture.ModGroupService.Favourites!.Id;
        await fixture.ModGroupService.AddModsAsync(favouritesId, [favourite.Id], [], TestContext.Current.CancellationToken);
        Mod newMod = await fixture.AddModOnApiAsync(TestMod.Factory.Create("New"));
        fixture.Handler.AnswerStatus(new GetModGroupsRequest(), HttpStatusCode.InternalServerError);

        ModSyncStatus status = await fixture.SyncAsync();

        SyncAssert.Failed(ModSyncFailure.ApiError, status);
        Mod phoneMod = Assert.Single(await fixture.GetPhoneModsAsync(), mod => mod.Id == newMod.Id);
        Assert.True(fixture.LocalModStorage.IsFullyPresent(phoneMod));
        Assert.True(fixture.ModGroupService.IsFavourite(favourite.Id));
    }

    [Fact]
    public async Task AFavouriteThePhoneDoesNotHaveYetShowsAfterTheNextSync()
    {
        await using ModSyncFixture fixture = await ModSyncFixture.Factory.StartAsync();
        Mod firstMod = await fixture.AddModOnApiAsync(TestMod.Factory.Create("First"));
        await fixture.SyncAsync();
        Mod newMod = await fixture.AddModOnApiAsync(TestMod.Factory.Create("New"));
        Guid favouritesId = fixture.ModGroupService.Favourites!.Id;
        using HttpResponseMessage response = await fixture.Api.SendAsync(new AddModsToGroupRequest(favouritesId, [newMod.Id]));

        ModGroupChangeResult result = await fixture.ModGroupService.AddModsAsync(favouritesId, [firstMod.Id], [], TestContext.Current.CancellationToken);
        await fixture.SyncAsync();

        Assert.Equal(ModGroupChangeOutcome.Done, result.Outcome);
        Assert.True(fixture.ModGroupService.IsFavourite(firstMod.Id));
        Assert.True(fixture.ModGroupService.IsFavourite(newMod.Id));
    }
}
