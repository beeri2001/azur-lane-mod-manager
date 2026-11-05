using System.Net;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests.Drafts;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Api.Tests.Drafts;

public sealed class DraftListTests
{
    [Fact]
    public async Task IsEmptyAtTheStart()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);

        List<ModDraft> drafts = await host.GetDraftsAsync();

        Assert.Empty(drafts);
    }

    [Fact]
    public async Task ShowsAnOpenDraftWithWhatHasArrived()
    {
        DateTime testStart = DateTime.UtcNow;
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Listed mod", preview: TestMod.PngImage);
        Guid modId = await testMod.StartDraftAsync(host);
        string[] targetPaths = testMod.Files.Keys.ToArray();
        string sentPath = targetPaths[0];
        byte[] sentContent = testMod.Files[sentPath];
        using HttpResponseMessage uploadResponse = await testMod.UploadFileAsync(host, modId, sentPath);

        ModDraft draft = Assert.Single(await host.GetDraftsAsync());
        IEnumerable<string> announcedQuery =
            from file in draft.Files
            orderby file.TargetPath
            select file.TargetPath;
        List<string> announcedPaths = announcedQuery.ToList();

        Assert.Equal(modId, draft.Id);
        Assert.Equal("Listed mod", draft.Name);
        Assert.Equal(targetPaths, announcedPaths);
        Assert.True(draft.ExpectsPreview);
        Assert.False(draft.PreviewReceived);
        ModDraftFile receivedFile = Assert.Single(draft.Files, file => file.IsReceived);
        Assert.Equal(sentPath, receivedFile.TargetPath);
        Assert.Equal(TestMod.HashOf(sentContent), receivedFile.ContentHash);
        Assert.Equal(sentContent.Length, receivedFile.ContentLength);
        Assert.True(draft.LastActivityUtc >= testStart);
    }

    [Fact]
    public async Task LeavesOutCommittedAndCancelledDrafts()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        await TestMod.Factory.Create("Committed mod").UploadAndCommitAsync(host);
        Guid cancelledId = await TestMod.Factory.Create("Cancelled mod").StartDraftAsync(host);
        using HttpResponseMessage cancelResponse = await host.SendAsync(new CancelModDraftRequest(cancelledId));

        List<ModDraft> drafts = await host.GetDraftsAsync();

        Assert.Empty(drafts);
    }

    [Fact]
    public async Task LetsAClientThatLostTheIdFinishItsDraftByName()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Interrupted mod");
        Guid modId = await testMod.StartDraftAsync(host);
        string[] targetPaths = testMod.Files.Keys.ToArray();
        using HttpResponseMessage firstUpload = await testMod.UploadFileAsync(host, modId, targetPaths[0]);

        // The client forgot the id: it finds its draft by name and sends what did not arrive.
        ModDraft foundDraft = Assert.Single(await host.GetDraftsAsync(), draft => draft.Name == testMod.Start.Name);
        IEnumerable<string> missingQuery =
            from file in foundDraft.Files
            where !file.IsReceived
            select file.TargetPath;
        string missingPath = Assert.Single(missingQuery);
        using HttpResponseMessage secondUpload = await testMod.UploadFileAsync(host, foundDraft.Id, missingPath);
        using HttpResponseMessage commitResponse = await host.SendAsync(new CommitModDraftRequest(foundDraft.Id));

        Assert.Equal(modId, foundDraft.Id);
        Assert.Equal(targetPaths[1], missingPath);
        Assert.Equal(HttpStatusCode.Created, commitResponse.StatusCode);
        Assert.Empty(await host.GetDraftsAsync());
    }
}
