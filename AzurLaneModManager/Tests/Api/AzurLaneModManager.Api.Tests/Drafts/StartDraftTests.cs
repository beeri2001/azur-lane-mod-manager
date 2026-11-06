using System.Net;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests.Drafts;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;
using AzurLaneModManager.Mods.Previews;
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
            host.SendAsync(new StartModDraftRequest(Guid.NewGuid(), start));
    }

    // The answer to a start can be lost on the way; the client then sends the same start again.
    [Fact]
    public async Task AStartSentAgainKeepsItsDraft()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Started twice");
        Guid modId = await testMod.StartDraftAsync(host);

        using HttpResponseMessage response = await host.SendAsync(new StartModDraftRequest(modId, testMod.Start));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(modId, Assert.Single(await host.GetDraftsAsync()).Id);
    }

    [Fact]
    public async Task RefusesAnIdThatAnotherDraftOrAModHas()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Guid draftId = await TestMod.Factory.Create("Open draft").StartDraftAsync(host);
        Mod mod = await TestMod.Factory.Create("Committed mod").UploadAndCommitAsync(host);

        using HttpResponseMessage draftIdResponse = await host.SendAsync(new StartModDraftRequest(draftId, TestMod.Factory.Create("Another mod").Start));
        using HttpResponseMessage modIdResponse = await host.SendAsync(new StartModDraftRequest(mod.Id, TestMod.Factory.Create("Yet another mod").Start));
        using HttpResponseMessage emptyIdResponse = await host.SendAsync(new StartModDraftRequest(Guid.Empty, TestMod.Factory.Create("Mod without id").Start));

        Assert.Equal(HttpStatusCode.Conflict, draftIdResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, modIdResponse.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, emptyIdResponse.StatusCode);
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

            using HttpResponseMessage response = await host.SendAsync(new StartModDraftRequest(Guid.NewGuid(), start));

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
    }

    [Fact]
    public async Task RefusesAPreviewPlacementOutsideItsLimits()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ModDraftStart start = TestMod.Factory.Create("Mod placed too far").Start;
        start.PreviewPlacement = new ModPreviewPlacement { CardZoom = ModPreviewPlacement.MaximumZoom + 1 };

        using HttpResponseMessage response = await host.SendAsync(new StartModDraftRequest(Guid.NewGuid(), start));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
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

        using HttpResponseMessage response = await host.SendAsync(new StartModDraftRequest(Guid.NewGuid(), start));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
