using System.Net;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests;
using AzurLaneModManager.ApiContract.Requests.Edits;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Edits;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Api.Tests.Mods;

public sealed class DuplicateTests
{
    [Fact]
    public async Task CopiesTheModWithItsFilesAndPreviewUnderTheNewName()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Original", fileCount: 3, preview: TestMod.PngImage);
        Mod mod = await testMod.UploadAndCommitAsync(host);

        using HttpResponseMessage response = await host.SendAsync(new DuplicateModRequest(mod.Id, new ModDuplicate { Name = "Copy" }));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Mod copy = await ApiTestHost.ReadJsonAsync<Mod>(response);
        Assert.NotEqual(mod.Id, copy.Id);
        Assert.Equal("Copy", copy.Name);
        Assert.Equal(mod.Category, copy.Category);
        Assert.Equal(1, copy.Revision);
        Assert.True(copy.HasPreviewImage);
        Assert.Equal(mod.Files.Select(file => (file.TargetPath, file.ContentHash)).Order(), copy.Files.Select(file => (file.TargetPath, file.ContentHash)).Order());
        Assert.Empty(copy.Files.Select(file => file.Id).Intersect(mod.Files.Select(file => file.Id)));
        foreach (ModFile file in copy.Files)
            Assert.Equal(testMod.Files[file.TargetPath], await DownloadAsync(host, new GetModFileRequest(copy.Id, file.Id)));
        Assert.Equal(TestMod.PngImage, await DownloadAsync(host, new GetModPreviewRequest(copy.Id)));
        Assert.Equal(2, (await host.GetModsAsync()).Count);
    }

    [Fact]
    public async Task TheCopyHasTheShipsOfTheOriginal()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Original", fileCount: 1);
        testMod.Start.ShipOrCharacterIds = [TestShips.Takao, TestShips.Atago];
        Mod mod = await testMod.UploadAndCommitAsync(host);

        using HttpResponseMessage response = await host.SendAsync(new DuplicateModRequest(mod.Id, new ModDuplicate { Name = "Copy" }));
        Mod copy = await ApiTestHost.ReadJsonAsync<Mod>(response);

        Assert.Equal([TestShips.Takao, TestShips.Atago], copy.ShipOrCharacterIds);
    }

    [Fact]
    public async Task TheCopyKeepsItsFilesWhenTheOriginalIsDeleted()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Deleted original", fileCount: 1);
        Mod mod = await testMod.UploadAndCommitAsync(host);
        using HttpResponseMessage duplicateResponse = await host.SendAsync(new DuplicateModRequest(mod.Id, new ModDuplicate { Name = "Surviving copy" }));
        Mod copy = await ApiTestHost.ReadJsonAsync<Mod>(duplicateResponse);

        using HttpResponseMessage deleteResponse = await host.SendAsync(new DeleteModRequest(mod.Id));

        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        ModFile file = Assert.Single(copy.Files);
        Assert.Equal(testMod.Files[file.TargetPath], await DownloadAsync(host, new GetModFileRequest(copy.Id, file.Id)));
    }

    [Fact]
    public async Task DoesNotCopyAnEditInProgress()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Being edited", fileCount: 1).UploadAndCommitAsync(host);
        string path = Assert.Single(mod.Files).TargetPath;
        ModEditStart start = new ModEditStart { Name = mod.Name, Category = mod.Category, UploadedFilePaths = [path] };
        using HttpResponseMessage startResponse = await host.SendAsync(new StartModEditRequest(mod.Id, start));
        using HttpResponseMessage uploadResponse = await host.SendAsync(new UploadModEditFileRequest(mod.Id, path, new MemoryStream([1, 2, 3])));

        using HttpResponseMessage response = await host.SendAsync(new DuplicateModRequest(mod.Id, new ModDuplicate { Name = "Copy without edit" }));

        Mod copy = await ApiTestHost.ReadJsonAsync<Mod>(response);
        Assert.False(Directory.Exists(Path.Combine(host.GetModDirectory(copy.Id, copy.Name), ModDirectoryNames.EditDirectoryName)));
        Assert.Equal(Assert.Single(mod.Files).ContentHash, Assert.Single(copy.Files).ContentHash);
    }

    [Fact]
    public async Task RefusesANameThatIsTakenIncludingTheOriginalsOwn()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        await TestMod.Factory.Create("Other mod").UploadAndCommitAsync(host);
        await TestMod.Factory.Create("Drafted mod").StartDraftAsync(host);
        Mod mod = await TestMod.Factory.Create("Original").UploadAndCommitAsync(host);

        foreach (string name in new[] { "Original", "Other mod", "Drafted mod" })
        {
            using HttpResponseMessage response = await host.SendAsync(new DuplicateModRequest(mod.Id, new ModDuplicate { Name = name }));
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        }

        Assert.Equal(2, (await host.GetModsAsync()).Count);
    }

    [Fact]
    public async Task RefusesAnEmptyNameAndAnUnknownMod()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Original").UploadAndCommitAsync(host);

        using HttpResponseMessage emptyNameResponse = await host.SendAsync(new DuplicateModRequest(mod.Id, new ModDuplicate { Name = " " }));
        using HttpResponseMessage unknownModResponse = await host.SendAsync(new DuplicateModRequest(Guid.NewGuid(), new ModDuplicate { Name = "Copy" }));

        Assert.Equal(HttpStatusCode.BadRequest, emptyNameResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknownModResponse.StatusCode);
    }

    private static async Task<byte[]> DownloadAsync(ApiTestHost host, ApiRequest request)
    {
        using HttpResponseMessage response = await host.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);
    }
}
