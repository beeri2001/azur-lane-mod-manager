using System.Net;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Api.Tests.Drafts;

public sealed class StartDraftTests
{
    [Fact]
    public async Task RefusesANameThatAModOrAnOpenDraftAlreadyHas()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        await TestMod.Factory.Create("Committed mod").UploadAndCommitAsync(host);
        await TestMod.Factory.Create("Open draft").StartDraftAsync(host);

        using HttpResponseMessage modNameResponse = await StartAsync(TestMod.Factory.Create("Committed mod").Start);
        using HttpResponseMessage draftNameResponse = await StartAsync(TestMod.Factory.Create("Open draft").Start);

        Assert.Equal(HttpStatusCode.Conflict, modNameResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, draftNameResponse.StatusCode);

        Task<HttpResponseMessage> StartAsync(ModDraftStart start) =>
            host.SendAsync(new StartModDraftRequest(start));
    }

    [Fact]
    public async Task RefusesMetadataThatIsNotComplete()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);

        await AssertRefusedAsync(start => start.Name = "   ");
        await AssertRefusedAsync(start => start.Category = string.Empty);
        await AssertRefusedAsync(start => start.FilePaths = []);

        async Task AssertRefusedAsync(Action<ModDraftStart> spoil)
        {
            ModDraftStart start = TestMod.Factory.Create("Incomplete mod").Start;
            spoil(start);

            using HttpResponseMessage response = await host.SendAsync(new StartModDraftRequest(start));

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
    }

    [Theory]
    [InlineData("AssetBundles/../../outside", "AssetBundles/painting/x")]
    [InlineData("AssetBundles/painting/x", "AssetBundles/painting/x")]
    [InlineData("AssetBundles/painting/x", "assetbundles/PAINTING/X")]
    public async Task RefusesAPathThatLeavesTheModsDirectoryOrIsAnnouncedTwice(string firstPath, string secondPath)
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ModDraftStart start = TestMod.Factory.Create("Mod with bad paths").Start;
        start.FilePaths = [firstPath, secondPath];

        using HttpResponseMessage response = await host.SendAsync(new StartModDraftRequest(start));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
