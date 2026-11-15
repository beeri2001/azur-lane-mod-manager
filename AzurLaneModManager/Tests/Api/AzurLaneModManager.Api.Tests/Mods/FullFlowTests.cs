using System.Net;
using System.Net.Http.Headers;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests.Drafts;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Api.Tests.Mods;

public sealed class FullFlowTests
{
    [Fact]
    public async Task UploadsCommitsAndServesThreeMods()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod[] testMods =
        [
            TestMod.Factory.Create("First mod", fileCount: 3, preview: TestMod.PngImage),
            TestMod.Factory.Create("Second mod"),
            TestMod.Factory.Create("Third mod", fileCount: 1)
        ];

        foreach (TestMod testMod in testMods)
            await UploadAllFilesAtOnceAndCommitAsync(testMod);

        List<Mod> mods = await host.GetModsAsync();

        Assert.Equal(3, mods.Count);
        foreach (TestMod testMod in testMods)
            await CheckServedAsync(testMod, Assert.Single(mods, mod => mod.Name == testMod.Start.Name));

        async Task UploadAllFilesAtOnceAndCommitAsync(TestMod testMod)
        {
            Guid modId = await testMod.StartDraftAsync(host);

            IEnumerable<Task> uploads =
                from targetPath in testMod.Files.Keys
                select UploadAndCheckAsync(testMod, modId, targetPath);
            await Task.WhenAll(uploads);

            if (testMod.Preview is not null)
            {
                using HttpResponseMessage previewResponse =
                    await host.SendAsync(new UploadModDraftPreviewRequest(modId, new MemoryStream(testMod.Preview)));
                Assert.Equal(HttpStatusCode.NoContent, previewResponse.StatusCode);
            }

            using HttpResponseMessage commitResponse = await host.SendAsync(new CommitModDraftRequest(modId));
            Assert.Equal(HttpStatusCode.Created, commitResponse.StatusCode);
            Mod committedMod = await ApiTestHost.ReadJsonAsync<Mod>(commitResponse);
            Assert.Equal(modId, committedMod.Id);
        }

        async Task UploadAndCheckAsync(TestMod testMod, Guid modId, string targetPath)
        {
            using HttpResponseMessage response = await testMod.UploadFileAsync(host, modId, targetPath);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            ModDraftFile file = await ApiTestHost.ReadJsonAsync<ModDraftFile>(response);
            byte[] sentContent = testMod.Files[targetPath];
            Assert.Equal(TestMod.HashOf(sentContent), file.ContentHash);
            Assert.Equal(sentContent.Length, file.ContentLength);
        }

        async Task CheckServedAsync(TestMod testMod, Mod mod)
        {
            Assert.Equal(testMod.Files.Count, mod.Files.Count);
            foreach (ModFile file in mod.Files)
            {
                using HttpResponseMessage fileResponse = await host.SendAsync(new GetModFileRequest(mod.Id, file.Id));
                byte[] served = await fileResponse.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);
                Assert.Equal(testMod.Files[file.TargetPath], served);
            }

            Assert.Equal(testMod.Preview is not null, mod.HasPreviewImage);
            if (testMod.Preview is null)
                return;

            using HttpResponseMessage previewResponse = await host.SendAsync(new GetModPreviewRequest(mod.Id));
            byte[] servedPreview = await previewResponse.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);
            Assert.Equal(testMod.Preview, servedPreview);
        }
    }

    [Fact]
    public async Task ServesPartOfAFileForARangeRequest()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Resumed mod", fileCount: 1);
        Mod mod = await testMod.UploadAndCommitAsync(host);
        ModFile file = Assert.Single(mod.Files);
        byte[] content = testMod.Files[file.TargetPath];

        // The phone resumes an interrupted download by asking for the rest of the file.
        HttpRequestMessage request = new GetModFileRequest(mod.Id, file.Id).ToHttpRequest(host.Client.BaseAddress!);
        request.Headers.Range = new RangeHeaderValue(100, 199);
        using HttpResponseMessage response = await host.Client.SendAsync(request, TestContext.Current.CancellationToken);
        byte[] served = await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.PartialContent, response.StatusCode);
        Assert.Equal(content[100..200], served);
    }
}
