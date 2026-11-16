using System.Net;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests.Drafts;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Api.Tests;

public sealed class RestartTests
{
    [Fact]
    public async Task AHalfSentDraftSurvivesARestartAndCanBeFinishedAfterIt()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestMod testMod = TestMod.Factory.Create("Mod across a restart");
        string[] targetPaths = testMod.Files.Keys.ToArray();
        string sentPath = targetPaths[0];
        string laterPath = targetPaths[1];
        byte[] sentContent = testMod.Files[sentPath];
        Guid modId;
        await using (ApiTestHost firstHost = await ApiTestHost.StartAsync(directory.Path))
        {
            modId = await testMod.StartDraftAsync(firstHost);
            using HttpResponseMessage firstUpload = await testMod.UploadFileAsync(firstHost, modId, sentPath);
        }

        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ModDraft draft = Assert.Single(await host.GetDraftsAsync());
        ModDraftFile receivedFile = Assert.Single(draft.Files, file => file.TargetPath == sentPath);
        ModDraftFile missingFile = Assert.Single(draft.Files, file => file.TargetPath == laterPath);
        using HttpResponseMessage secondUpload = await testMod.UploadFileAsync(host, modId, laterPath);
        using HttpResponseMessage commitResponse = await host.SendAsync(new CommitModDraftRequest(modId));
        Mod mod = await ApiTestHost.ReadJsonAsync<Mod>(commitResponse);

        Assert.Equal(modId, draft.Id);
        Assert.Equal(TestMod.HashOf(sentContent), receivedFile.ContentHash);
        Assert.Equal(sentContent.Length, receivedFile.ContentLength);
        Assert.False(missingFile.IsReceived);
        Assert.Equal(HttpStatusCode.OK, secondUpload.StatusCode);
        Assert.Equal(HttpStatusCode.Created, commitResponse.StatusCode);
        Assert.Equal(2, mod.Files.Count);
        Assert.Empty(await host.GetDraftsAsync());
    }

    [Fact]
    public async Task ACommittedModSurvivesARestartAndItsFilesStillDownload()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestMod testMod = TestMod.Factory.Create("Lasting mod");
        await using (ApiTestHost firstHost = await ApiTestHost.StartAsync(directory.Path))
            await testMod.UploadAndCommitAsync(firstHost);

        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = Assert.Single(await host.GetModsAsync());

        Assert.Equal(testMod.Start.Name, mod.Name);
        foreach (ModFile file in mod.Files)
        {
            using HttpResponseMessage response = await host.SendAsync(new GetModFileRequest(mod.Id, file.Id));
            byte[] served = await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);
            Assert.Equal(testMod.Files[file.TargetPath], served);
        }
    }
}
