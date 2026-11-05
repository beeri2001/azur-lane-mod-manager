using System.Net;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests;
using AzurLaneModManager.ApiContract.Requests.Drafts;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Api.Tests.Mods;

public sealed class DraftsAndModsTests
{
    [Fact]
    public async Task TheModEndpointsDoNotKnowADraft()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Draft only", preview: TestMod.PngImage);
        Guid draftId = await testMod.StartDraftAsync(host);
        using HttpResponseMessage uploadResponse = await testMod.UploadFileAsync(host, draftId, testMod.Files.Keys.First());
        ModDraft draft = Assert.Single(await host.GetDraftsAsync());
        Guid fileId = draft.Files.First(file => file.IsReceived).Id;

        await AssertNotFoundAsync(new GetModRequest(draftId));
        await AssertNotFoundAsync(new GetModPreviewRequest(draftId));
        await AssertNotFoundAsync(new GetModFileRequest(draftId, fileId));
        await AssertNotFoundAsync(new DeleteModRequest(draftId));

        Assert.Empty(await host.GetModsAsync());
        Assert.Single(await host.GetDraftsAsync());

        async Task AssertNotFoundAsync(ApiRequest request)
        {
            using HttpResponseMessage response = await host.SendAsync(request);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
    }

    [Fact]
    public async Task TheDraftEndpointsDoNotKnowACommittedMod()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Committed mod", preview: TestMod.PngImage);
        Mod mod = await testMod.UploadAndCommitAsync(host);

        await AssertNotFoundAsync(new UploadModDraftFileRequest(mod.Id, testMod.Files.Keys.First(), new MemoryStream([1])));
        await AssertNotFoundAsync(new UploadModDraftPreviewRequest(mod.Id, new MemoryStream(TestMod.PngImage)));
        await AssertNotFoundAsync(new CommitModDraftRequest(mod.Id));
        await AssertNotFoundAsync(new CancelModDraftRequest(mod.Id));

        using HttpResponseMessage modResponse = await host.SendAsync(new GetModRequest(mod.Id));
        Assert.Equal(HttpStatusCode.OK, modResponse.StatusCode);

        async Task AssertNotFoundAsync(ApiRequest request)
        {
            using HttpResponseMessage response = await host.SendAsync(request);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
    }
}
