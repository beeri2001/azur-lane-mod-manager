using System.Net;
using System.Security.Cryptography;
using AzurLaneModManager.Api.Drafts;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests.Drafts;
using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;
using AzurLaneModManager.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Api.Tests.Drafts;

public sealed class UploadTests
{
    private readonly ModDirectoryLayout _modDirectoryLayout = new ModDirectoryLayout();

    [Fact]
    public async Task AcceptsOnlyTheFilesTheDraftAnnounced()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Announcing mod");
        Guid modId = await testMod.StartDraftAsync(host);
        string announcedPath = testMod.Files.Keys.First();

        using HttpResponseMessage unannouncedResponse = await host.SendAsync(
            new UploadModDraftFileRequest(modId, "AssetBundles/painting/unannounced", new MemoryStream([1, 2, 3])));
        using HttpResponseMessage announcedResponse = await testMod.UploadFileAsync(host, modId, announcedPath);

        Assert.Equal(HttpStatusCode.BadRequest, unannouncedResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, announcedResponse.StatusCode);
    }

    [Fact]
    public async Task ReplacesAFileThatIsSentAgainAndMatchesItsPathIgnoringLetterCase()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Resent mod", fileCount: 1);
        Guid modId = await testMod.StartDraftAsync(host);
        string announcedPath = testMod.Files.Keys.Single();
        byte[] newContent = [9, 8, 7, 6];
        using HttpResponseMessage firstResponse = await testMod.UploadFileAsync(host, modId, announcedPath);

        using HttpResponseMessage secondResponse = await host.SendAsync(
            new UploadModDraftFileRequest(modId, announcedPath.ToUpperInvariant(), new MemoryStream(newContent)));

        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
        ModDraft draft = await GetDraftAsync(host, modId);
        ModDraftFile storedFile = Assert.Single(draft.Files);
        Assert.Equal(announcedPath, storedFile.TargetPath);
        Assert.Equal(TestMod.HashOf(newContent), storedFile.ContentHash);
        Assert.Equal(newContent.Length, storedFile.ContentLength);
    }

    [Fact]
    public async Task RefusesAPreviewTheDraftDidNotAnnounce()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Guid modId = await TestMod.Factory.Create("Mod without preview").StartDraftAsync(host);

        using HttpResponseMessage response =
            await host.SendAsync(new UploadModDraftPreviewRequest(modId, new MemoryStream(TestMod.PngImage)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RefusesAPreviewThatIsNeitherPngNorJpegAndStoresNothing()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Mod with a bad preview", preview: TestMod.JpegImage);
        Guid modId = await testMod.StartDraftAsync(host);
        byte[] notAnImage = "GIF89a, not accepted"u8.ToArray();

        using HttpResponseMessage response =
            await host.SendAsync(new UploadModDraftPreviewRequest(modId, new MemoryStream(notAnImage)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        string modDirectory = host.GetModDirectory(modId, testMod.Start.Name);
        string[] leftOver = Directory.Exists(modDirectory) ? Directory.GetFileSystemEntries(modDirectory) : [];
        Assert.Empty(leftOver);
    }

    [Fact]
    public async Task AcceptsAJpegPreview()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Mod with a JPEG preview", preview: TestMod.JpegImage);

        Mod mod = await testMod.UploadAndCommitAsync(host);

        Assert.True(mod.HasPreviewImage);
        Assert.True(File.Exists(Path.Combine(host.GetModDirectory(mod.Id, mod.Name), "preview.jpg")));
    }

    [Fact]
    public async Task StoresAFileLargerThanTheDefaultRequestLimit()
    {
        // Kestrel refuses request bodies over 30 MB unless the endpoint lifts the limit.
        // The in-process test server has no such limit, so this proves that a large body is hashed and stored correctly, not that the limit is lifted.
        const long largeLength = 40L * 1024 * 1024;
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Large mod", fileCount: 1);
        Guid modId = await testMod.StartDraftAsync(host);
        string targetPath = testMod.Files.Keys.Single();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        string expectedHash;
        await using (GeneratedStream expectedContent = new GeneratedStream(largeLength))
            expectedHash = Convert.ToHexString(await SHA256.HashDataAsync(expectedContent, cancellationToken)).ToLowerInvariant();

        using HttpResponseMessage uploadResponse =
            await host.SendAsync(new UploadModDraftFileRequest(modId, targetPath, new GeneratedStream(largeLength)));
        ModDraftFile file = await ApiTestHost.ReadJsonAsync<ModDraftFile>(uploadResponse);
        using HttpResponseMessage commitResponse = await host.SendAsync(new CommitModDraftRequest(modId));

        Assert.Equal(expectedHash, file.ContentHash);
        Assert.Equal(largeLength, file.ContentLength);
        Assert.Equal(HttpStatusCode.Created, commitResponse.StatusCode);
    }

    [Fact]
    public async Task ReceivesTwoFilesOfOneDraftSentAtTheSameTime()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Parallel mod");
        Guid modId = await testMod.StartDraftAsync(host);

        IEnumerable<Task<HttpResponseMessage>> uploads =
            from targetPath in testMod.Files.Keys
            select testMod.UploadFileAsync(host, modId, targetPath);
        HttpResponseMessage[] responses = await Task.WhenAll(uploads);

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        ModDraft draft = await GetDraftAsync(host, modId);
        Assert.All(draft.Files, file => Assert.Equal(TestMod.HashOf(testMod.Files[file.TargetPath]), file.ContentHash));

        foreach (HttpResponseMessage response in responses)
            response.Dispose();
    }

    // What arrived counts by its hash, so a client may skip the file next time; a broken transfer must not cut it off.
    [Fact]
    public async Task KeepsAFileThatArrivedWhenSendingItAgainBreaksOff()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ModDraftService drafts = host.Services.GetRequiredService<ModDraftService>();
        TestMod testMod = TestMod.Factory.Create("Mod sent again", fileCount: 1);
        Guid modId = await testMod.StartDraftAsync(host);
        string targetPath = testMod.Files.Keys.Single();
        byte[] content = testMod.Files[targetPath];
        using HttpResponseMessage firstResponse = await testMod.UploadFileAsync(host, modId, targetPath);

        await Assert.ThrowsAsync<IOException>(() => drafts.SaveFileAsync(modId, targetPath, new BreakingStream(content), TestContext.Current.CancellationToken));

        string filePath = Path.Combine(host.GetModDirectory(modId, testMod.Start.Name), _modDirectoryLayout.GetRelativeFilePath(targetPath));
        Assert.Equal(content, File.ReadAllBytes(filePath));
        Assert.Single(Directory.GetFiles(Path.GetDirectoryName(filePath)!));
        Assert.Equal(TestMod.HashOf(content), Assert.Single((await GetDraftAsync(host, modId)).Files).ContentHash);
    }

    private static async Task<ModDraft> GetDraftAsync(ApiTestHost host, Guid modId) =>
        Assert.Single(await host.GetDraftsAsync(), draft => draft.Id == modId);

    // Gives the first byte of its content, then fails the way a dropped connection does.
    private sealed class BreakingStream : MemoryStream
    {
        public BreakingStream(byte[] content)
            : base(content)
        {
        }

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (Position > 0)
                throw new IOException("The connection dropped (made by the test).");

            return base.ReadAsync(buffer[..1], cancellationToken);
        }
    }
}
