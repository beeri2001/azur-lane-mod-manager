using System.Net;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.ModGroups;
using AzurLaneModManager.ApiContract.Requests.ModGroups;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Groups;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Api.Tests.ModGroups;

public sealed class ModGroupTests
{
    [Fact]
    public async Task ListsAnEmptyFavouritesGroupInANewCatalog()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);

        List<ModGroup> groups = await host.GetModGroupsAsync();

        ModGroup favourites = Assert.Single(groups);
        Assert.Equal(ModGroupKind.Favourites, favourites.Kind);
        Assert.Equal("Favourites", favourites.Name);
        Assert.Empty(favourites.Members);
    }

    [Fact]
    public async Task AddsAModToAGroupOnce()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Favourite mod").UploadAndCommitAsync(host);
        ModGroup favourites = await GetFavouritesAsync(host);

        using HttpResponseMessage addResponse = await host.SendAsync(new AddModsToGroupRequest(favourites.Id, [mod.Id]));
        ModGroupMember firstMember = Assert.Single((await GetFavouritesAsync(host)).Members);
        using HttpResponseMessage secondAddResponse = await host.SendAsync(new AddModsToGroupRequest(favourites.Id, [mod.Id]));
        ModGroupMember memberAfterSecondAdd = Assert.Single((await GetFavouritesAsync(host)).Members);

        Assert.Equal(HttpStatusCode.NoContent, addResponse.StatusCode);
        Assert.Equal(mod.Id, firstMember.ModId);
        Assert.Equal(favourites.Id, firstMember.GroupId);
        Assert.Equal(HttpStatusCode.NoContent, secondAddResponse.StatusCode);
        // Adding a member again changes nothing, not even when it was added.
        Assert.Equal(firstMember.AddedAt, memberAfterSecondAdd.AddedAt);
    }

    [Fact]
    public async Task RemovesAModFromAGroup()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod keptMod = await TestMod.Factory.Create("Kept mod").UploadAndCommitAsync(host);
        Mod removedMod = await TestMod.Factory.Create("Removed mod").UploadAndCommitAsync(host);
        ModGroup favourites = await GetFavouritesAsync(host);
        using HttpResponseMessage firstAddResponse = await host.SendAsync(new AddModsToGroupRequest(favourites.Id, [keptMod.Id]));
        using HttpResponseMessage secondAddResponse = await host.SendAsync(new AddModsToGroupRequest(favourites.Id, [removedMod.Id]));

        using HttpResponseMessage removeResponse = await host.SendAsync(new RemoveModFromGroupRequest(favourites.Id, removedMod.Id));
        using HttpResponseMessage secondRemoveResponse = await host.SendAsync(new RemoveModFromGroupRequest(favourites.Id, removedMod.Id));
        ModGroup favouritesAfter = await GetFavouritesAsync(host);

        Assert.Equal(HttpStatusCode.NoContent, removeResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, secondRemoveResponse.StatusCode);
        Assert.Equal(keptMod.Id, Assert.Single(favouritesAfter.Members).ModId);
        Assert.Equal(2, (await host.GetModsAsync()).Count);
    }

    [Fact]
    public async Task RefusesAGroupOrModThatDoesNotExist()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Some mod").UploadAndCommitAsync(host);
        ModGroup favourites = await GetFavouritesAsync(host);

        using HttpResponseMessage addToMissingGroupResponse = await host.SendAsync(new AddModsToGroupRequest(Guid.NewGuid(), [mod.Id]));
        using HttpResponseMessage addMissingModResponse = await host.SendAsync(new AddModsToGroupRequest(favourites.Id, [Guid.NewGuid()]));
        using HttpResponseMessage removeFromMissingGroupResponse = await host.SendAsync(new RemoveModFromGroupRequest(Guid.NewGuid(), mod.Id));

        Assert.Equal(HttpStatusCode.NotFound, addToMissingGroupResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, addMissingModResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, removeFromMissingGroupResponse.StatusCode);
        Assert.Empty((await GetFavouritesAsync(host)).Members);
    }

    [Fact]
    public async Task AsksBeforeReplacingAMemberThatChangesTheSameFile()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        // The test mods' game paths follow from their names, with a space and an underscore giving the same paths.
        Mod member = await TestMod.Factory.Create("Same files").UploadAndCommitAsync(host);
        Mod newMod = await TestMod.Factory.Create("Same_files", fileCount: 1).UploadAndCommitAsync(host);
        ModGroup favourites = await GetFavouritesAsync(host);
        using HttpResponseMessage addResponse = await host.SendAsync(new AddModsToGroupRequest(favourites.Id, [member.Id]));

        using HttpResponseMessage refusedResponse = await host.SendAsync(new AddModsToGroupRequest(favourites.Id, [newMod.Id]));
        ModGroupAddConflict conflict = await ApiTestHost.ReadJsonAsync<ModGroupAddConflict>(refusedResponse);
        ModGroup favouritesAfterRefusal = await GetFavouritesAsync(host);
        using HttpResponseMessage replaceResponse = await host.SendAsync(new AddModsToGroupRequest(favourites.Id, [newMod.Id], conflict.OverlappingMemberIds));
        ModGroup favouritesAfterReplacing = await GetFavouritesAsync(host);

        Assert.Equal(HttpStatusCode.Conflict, refusedResponse.StatusCode);
        Assert.Equal([member.Id], conflict.OverlappingMemberIds);
        Assert.Empty(conflict.ClashingModIds);
        Assert.Equal(member.Id, Assert.Single(favouritesAfterRefusal.Members).ModId);
        Assert.Equal(HttpStatusCode.NoContent, replaceResponse.StatusCode);
        Assert.Equal(newMod.Id, Assert.Single(favouritesAfterReplacing.Members).ModId);
    }

    [Fact]
    public async Task AddsSeveralModsAtOnce()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod firstMod = await TestMod.Factory.Create("First mod").UploadAndCommitAsync(host);
        Mod secondMod = await TestMod.Factory.Create("Second mod").UploadAndCommitAsync(host);
        ModGroup favourites = await GetFavouritesAsync(host);

        using HttpResponseMessage addResponse = await host.SendAsync(new AddModsToGroupRequest(favourites.Id, [firstMod.Id, secondMod.Id, firstMod.Id]));
        ModGroup favouritesAfter = await GetFavouritesAsync(host);

        Assert.Equal(HttpStatusCode.NoContent, addResponse.StatusCode);
        Assert.Equal(new[] { firstMod.Id, secondMod.Id }.Order(), favouritesAfter.Members.Select(member => member.ModId).Order());
    }

    [Fact]
    public async Task DeletingAModTakesItOutOfItsGroups()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Deleted favourite").UploadAndCommitAsync(host);
        ModGroup favourites = await GetFavouritesAsync(host);
        using HttpResponseMessage addResponse = await host.SendAsync(new AddModsToGroupRequest(favourites.Id, [mod.Id]));

        using HttpResponseMessage deleteResponse = await host.SendAsync(new DeleteModRequest(mod.Id));

        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        Assert.Empty((await GetFavouritesAsync(host)).Members);
    }

    private static async Task<ModGroup> GetFavouritesAsync(ApiTestHost host) =>
        Assert.Single(await host.GetModGroupsAsync(), group => group.Kind == ModGroupKind.Favourites);
}
