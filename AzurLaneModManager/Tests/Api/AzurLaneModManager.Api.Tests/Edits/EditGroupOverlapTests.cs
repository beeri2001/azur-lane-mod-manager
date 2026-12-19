using System.Net;
using System.Text.Json;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Requests.Edits;
using AzurLaneModManager.ApiContract.Requests.ModGroups;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Edits;
using AzurLaneModManager.Mods.Groups;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Api.Tests.Edits;

/// <summary>
/// Edits that give a mod a game file which another mod in the same group changes too.
/// </summary>
public sealed class EditGroupOverlapTests
{
    [Fact]
    public async Task AsksBeforeAnEditTakesAnotherModOutOfTheGroup()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod editedMod = await TestMod.Factory.Create("Edited mod").UploadAndCommitAsync(host);
        Mod otherMod = await TestMod.Factory.Create("Other mod").UploadAndCommitAsync(host);
        Guid favouritesId = await AddToFavouritesAsync(host, editedMod.Id, otherMod.Id);
        string sharedPath = otherMod.Files[0].TargetPath;
        string modDirectory = host.GetModDirectory(editedMod.Id, editedMod.Name);
        List<string> filesBefore = FindFiles(modDirectory);
        await StartEditAsync(host, editedMod, sharedPath, "New name", [editedMod.Files[0].TargetPath]);
        List<string> filesWithUpload = FindFiles(modDirectory);

        using HttpResponseMessage refusedResponse = await host.SendAsync(new CommitModEditRequest(editedMod.Id));
        List<ModGroupOverlap> overlaps = await ReadGroupOverlapsAsync(refusedResponse);
        Mod modAfterRefusal = Assert.Single(await host.GetModsAsync(), mod => mod.Id == editedMod.Id);
        List<string> filesAfterRefusal = FindFiles(modDirectory);
        List<Guid> memberIdsAfterRefusal = await GetFavouriteModIdsAsync(host);
        using HttpResponseMessage agreedResponse = await host.SendAsync(new CommitModEditRequest(editedMod.Id, overlaps));
        Mod modAfterCommit = await ApiTestHost.ReadJsonAsync<Mod>(agreedResponse);

        Assert.Equal(HttpStatusCode.Conflict, refusedResponse.StatusCode);
        ModGroupOverlap overlap = Assert.Single(overlaps);
        Assert.Equal(favouritesId, overlap.GroupId);
        Assert.Equal([otherMod.Id], overlap.ModIds);
        Assert.Equal(editedMod.Revision, modAfterRefusal.Revision);
        // Only the uploaded file was added, in the edit's own directory; the refusal moved nothing.
        Assert.Equal(filesBefore.Count + 1, filesWithUpload.Count);
        Assert.Equal(filesWithUpload, filesAfterRefusal);
        Assert.Equal(new[] { editedMod.Id, otherMod.Id }.Order(), memberIdsAfterRefusal.Order());
        Assert.Equal(HttpStatusCode.OK, agreedResponse.StatusCode);
        Assert.Equal("New name", modAfterCommit.Name);
        Assert.Equal(new[] { editedMod.Files[0].TargetPath, sharedPath }.Order(), modAfterCommit.Files.Select(file => file.TargetPath).Order());
        Assert.Equal([editedMod.Id], await GetFavouriteModIdsAsync(host));
    }

    [Fact]
    public async Task AnEditOfAModOutsideTheGroupIsNotRefused()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod editedMod = await TestMod.Factory.Create("Edited mod").UploadAndCommitAsync(host);
        Mod favourite = await TestMod.Factory.Create("Favourite").UploadAndCommitAsync(host);
        await AddToFavouritesAsync(host, favourite.Id);
        await StartEditAsync(host, editedMod, favourite.Files[0].TargetPath, editedMod.Name, editedMod.Files.Select(file => file.TargetPath).ToList());

        using HttpResponseMessage response = await host.SendAsync(new CommitModEditRequest(editedMod.Id));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal([favourite.Id], await GetFavouriteModIdsAsync(host));
    }

    private static async Task<Guid> AddToFavouritesAsync(ApiTestHost host, params Guid[] modIds)
    {
        ModGroup favourites = Assert.Single(await host.GetModGroupsAsync());
        using HttpResponseMessage response = await host.SendAsync(new AddModsToGroupRequest(favourites.Id, modIds));
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        return favourites.Id;
    }

    private static async Task<List<Guid>> GetFavouriteModIdsAsync(ApiTestHost host) =>
        Assert.Single(await host.GetModGroupsAsync()).Members.Select(member => member.ModId).ToList();

    private static List<string> FindFiles(string directoryPath) =>
        Directory.GetFiles(directoryPath, "*", SearchOption.AllDirectories).Order().ToList();

    // Starts an edit that names the mod newName, keeps only the files at keptPaths and adds one at addedPath, and sends that file.
    private static async Task StartEditAsync(ApiTestHost host, Mod mod, string addedPath, string newName, List<string> keptPaths)
    {
        ModEditStart start = new ModEditStart
        {
            Name = newName,
            Category = mod.Category,
            KeptFilePaths = keptPaths,
            UploadedFilePaths = [addedPath]
        };
        using HttpResponseMessage startResponse = await host.SendAsync(new StartModEditRequest(mod.Id, start));
        Assert.Equal(HttpStatusCode.Created, startResponse.StatusCode);

        using HttpResponseMessage uploadResponse = await host.SendAsync(new UploadModEditFileRequest(mod.Id, addedPath, new MemoryStream([1, 2, 3])));
        Assert.Equal(HttpStatusCode.OK, uploadResponse.StatusCode);
    }

    private static async Task<List<ModGroupOverlap>> ReadGroupOverlapsAsync(HttpResponseMessage response)
    {
        JsonElement problem = await ApiTestHost.ReadJsonAsync<JsonElement>(response);

        return problem.GetProperty("groupOverlaps").Deserialize<List<ModGroupOverlap>>(ApiJson.CreateOptions())!;
    }
}
