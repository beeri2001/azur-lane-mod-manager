using System.Net;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Api.Tests.Edits;

public sealed class EditTests
{
    [Fact]
    public async Task ChangesTheDetailsRenamesTheDirectoryAndRaisesTheRevision()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Old name", preview: TestMod.PngImage);
        Mod mod = await testMod.UploadAndCommitAsync(host);
        ModEditStart start = CreateStartKeepingEverything(mod);
        start.Name = "New name";
        start.Description = "Changed";
        start.Tags = ["changed"];

        Mod editedMod = await EditAsync(host, mod.Id, start);

        Assert.Equal("New name", editedMod.Name);
        Assert.Equal("Changed", editedMod.Description);
        Assert.Equal(["changed"], editedMod.Tags);
        Assert.Equal(mod.Revision + 1, editedMod.Revision);
        Assert.Equal(mod.Files.Select(file => (file.Id, file.ContentHash)).Order(), editedMod.Files.Select(file => (file.Id, file.ContentHash)).Order());
        Assert.True(editedMod.HasPreviewImage);
        Assert.False(Directory.Exists(host.GetModDirectory(mod.Id, "Old name")));
        Assert.True(Directory.Exists(host.GetModDirectory(mod.Id, "New name")));
        foreach (ModFile file in editedMod.Files)
            Assert.Equal(testMod.Files[file.TargetPath], await DownloadFileAsync(host, mod.Id, file.Id));
        Assert.Equal(TestMod.PngImage, await DownloadPreviewAsync(host, mod.Id));
    }

    [Fact]
    public async Task ChangesTheShipsAndKeepsThemAfterARestart()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestMod testMod = TestMod.Factory.Create("Takao - Bunny");
        testMod.Start.ShipIds = [TestShips.Takao];
        Mod editedMod;
        await using (ApiTestHost host = await ApiTestHost.StartAsync(directory.Path))
        {
            Mod mod = await testMod.UploadAndCommitAsync(host);
            ModEditStart start = CreateStartKeepingEverything(mod);
            start.ShipIds = [TestShips.Atago];

            editedMod = await EditAsync(host, mod.Id, start);
        }

        await using ApiTestHost restartedHost = await ApiTestHost.StartAsync(directory.Path);
        Mod restartedMod = Assert.Single(await restartedHost.GetModsAsync());

        Assert.Equal([TestShips.Atago], editedMod.ShipIds);
        Assert.Equal([TestShips.Atago], restartedMod.ShipIds);
    }

    [Fact]
    public async Task ReplacesAddsAndRemovesFiles()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Changing files", fileCount: 3);
        Mod mod = await testMod.UploadAndCommitAsync(host);
        string[] paths = testMod.Files.Keys.ToArray();
        string keptPath = paths[0];
        string replacedPath = paths[1];
        string removedPath = paths[2];
        const string AddedPath = "AssetBundles/live2d/added_file";
        Dictionary<string, byte[]> uploads = new Dictionary<string, byte[]>
        {
            [replacedPath] = [1, 2, 3, 4],
            [AddedPath] = [5, 6, 7]
        };
        ModEditStart start = CreateStartKeepingEverything(mod);
        start.KeptFilePaths = [keptPath];
        start.UploadedFilePaths = uploads.Keys.ToList();

        Mod editedMod = await EditAsync(host, mod.Id, start, uploads);

        Assert.Equal([AddedPath, keptPath, replacedPath], editedMod.Files.Select(file => file.TargetPath).Order());
        ModFile keptFile = Assert.Single(editedMod.Files, file => file.TargetPath == keptPath);
        Assert.Equal(mod.Files.Single(file => file.TargetPath == keptPath).Id, keptFile.Id);
        Assert.Equal(testMod.Files[keptPath], await DownloadFileAsync(host, mod.Id, keptFile.Id));
        foreach ((string path, byte[] content) in uploads)
        {
            ModFile file = Assert.Single(editedMod.Files, modFile => modFile.TargetPath == path);
            Assert.Equal(TestMod.HashOf(content), file.ContentHash);
            Assert.Equal(content, await DownloadFileAsync(host, mod.Id, file.Id));
        }

        string modDirectory = host.GetModDirectory(mod.Id, mod.Name);
        Assert.False(File.Exists(Path.Combine(modDirectory, ModDirectoryLayout.GetRelativeFilePath(removedPath))));
        Assert.False(Directory.Exists(Path.Combine(modDirectory, ModDirectoryLayout.EditDirectoryName)));
    }

    [Fact]
    public async Task ReplacesThePreview()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("New preview", preview: TestMod.PngImage).UploadAndCommitAsync(host);
        ModEditStart start = CreateStartKeepingEverything(mod);
        start.PreviewChange = ModPreviewChange.Replace;

        Mod editedMod = await EditAsync(host, mod.Id, start, preview: TestMod.JpegImage);

        Assert.True(editedMod.HasPreviewImage);
        Assert.Equal(TestMod.JpegImage, await DownloadPreviewAsync(host, mod.Id));
    }

    [Fact]
    public async Task GivesAModWithoutAPreviewItsFirst()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("First preview").UploadAndCommitAsync(host);
        ModEditStart start = CreateStartKeepingEverything(mod);
        start.PreviewChange = ModPreviewChange.Replace;

        Mod editedMod = await EditAsync(host, mod.Id, start, preview: TestMod.PngImage);

        Assert.True(editedMod.HasPreviewImage);
        Assert.Equal(TestMod.PngImage, await DownloadPreviewAsync(host, mod.Id));
    }

    [Fact]
    public async Task RemovesThePreview()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("No more preview", preview: TestMod.PngImage).UploadAndCommitAsync(host);
        ModEditStart start = CreateStartKeepingEverything(mod);
        start.PreviewChange = ModPreviewChange.Remove;

        Mod editedMod = await EditAsync(host, mod.Id, start);

        Assert.False(editedMod.HasPreviewImage);
        using HttpResponseMessage previewResponse = await host.SendAsync(new GetModPreviewRequest(mod.Id));
        Assert.Equal(HttpStatusCode.NotFound, previewResponse.StatusCode);
    }

    [Fact]
    public async Task RenamesWhenOnlyTheLetterCaseChanges()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("letter case");
        Mod mod = await testMod.UploadAndCommitAsync(host);
        ModEditStart start = CreateStartKeepingEverything(mod);
        start.Name = "Letter Case";

        Mod editedMod = await EditAsync(host, mod.Id, start);

        Assert.Equal("Letter Case", editedMod.Name);
        string libraryDirectory = Path.GetDirectoryName(host.GetModDirectory(mod.Id, mod.Name))!;
        string directoryName = Path.GetFileName(Assert.Single(Directory.GetDirectories(libraryDirectory)));
        Assert.Equal(ModDirectoryLayout.GetDirectoryName(mod.Id, "Letter Case"), directoryName);
        foreach (ModFile file in editedMod.Files)
            Assert.Equal(testMod.Files[file.TargetPath], await DownloadFileAsync(host, mod.Id, file.Id));
    }

    [Fact]
    public async Task LeavesTheModAsItWasUntilTheCommit()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Unchanged until commit", fileCount: 1);
        Mod mod = await testMod.UploadAndCommitAsync(host);
        ModFile file = Assert.Single(mod.Files);
        ModEditStart start = CreateStartKeepingEverything(mod);
        start.Name = "Renamed later";
        start.KeptFilePaths = [];
        start.UploadedFilePaths = [file.TargetPath];
        await StartEditAsync(host, mod.Id, start);
        await UploadFileAsync(host, mod.Id, file.TargetPath, [1, 2, 3]);

        Mod modDuringEdit = Assert.Single(await host.GetModsAsync());

        Assert.Equal(mod.Name, modDuringEdit.Name);
        Assert.Equal(mod.Revision, modDuringEdit.Revision);
        Assert.Equal(testMod.Files[file.TargetPath], await DownloadFileAsync(host, mod.Id, file.Id));
    }

    [Fact]
    public async Task CancellingLeavesTheModAsItWasAndDeletesWhatArrived()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Cancelled edit", fileCount: 1);
        Mod mod = await testMod.UploadAndCommitAsync(host);
        ModFile file = Assert.Single(mod.Files);
        ModEditStart start = CreateStartKeepingEverything(mod);
        start.KeptFilePaths = [];
        start.UploadedFilePaths = [file.TargetPath];
        await StartEditAsync(host, mod.Id, start);
        await UploadFileAsync(host, mod.Id, file.TargetPath, [1, 2, 3]);

        using HttpResponseMessage cancelResponse = await host.SendAsync(new CancelModEditRequest(mod.Id));
        using HttpResponseMessage commitResponse = await host.SendAsync(new CommitModEditRequest(mod.Id));

        Assert.Equal(HttpStatusCode.NoContent, cancelResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, commitResponse.StatusCode);
        Assert.Equal(mod.Revision, Assert.Single(await host.GetModsAsync()).Revision);
        Assert.Equal(testMod.Files[file.TargetPath], await DownloadFileAsync(host, mod.Id, file.Id));
        Assert.False(Directory.Exists(Path.Combine(host.GetModDirectory(mod.Id, mod.Name), ModDirectoryLayout.EditDirectoryName)));
    }

    [Fact]
    public async Task AModCanBeEditedAgainAfterACommit()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Edited twice").UploadAndCommitAsync(host);
        ModEditStart firstStart = CreateStartKeepingEverything(mod);
        firstStart.Description = "First";
        Mod firstEdit = await EditAsync(host, mod.Id, firstStart);
        ModEditStart secondStart = CreateStartKeepingEverything(firstEdit);
        secondStart.Description = "Second";

        Mod secondEdit = await EditAsync(host, mod.Id, secondStart);

        Assert.Equal("Second", secondEdit.Description);
        Assert.Equal(mod.Revision + 2, secondEdit.Revision);
    }

    // The mod as it is, keeping every file and the preview: each test changes what it is about.
    private static ModEditStart CreateStartKeepingEverything(Mod mod) =>
        new ModEditStart
        {
            Name = mod.Name,
            Description = mod.Description,
            Authors = mod.Authors.ToList(),
            Source = mod.Source,
            Category = mod.Category,
            SubCategory = mod.SubCategory,
            ShipIds = mod.ShipIds.ToList(),
            Tags = mod.Tags.ToList(),
            KeptFilePaths = mod.Files.Select(file => file.TargetPath).ToList()
        };

    // Start the edit, send the files and the preview, and commit; returns the edited mod.
    private static async Task<Mod> EditAsync(ApiTestHost host, Guid modId, ModEditStart start, Dictionary<string, byte[]>? uploads = null, byte[]? preview = null)
    {
        await StartEditAsync(host, modId, start);

        foreach ((string path, byte[] content) in uploads ?? [])
            await UploadFileAsync(host, modId, path, content);

        if (preview is not null)
        {
            using HttpResponseMessage previewResponse = await host.SendAsync(new UploadModEditPreviewRequest(modId, new MemoryStream(preview)));
            Assert.Equal(HttpStatusCode.NoContent, previewResponse.StatusCode);
        }

        using HttpResponseMessage commitResponse = await host.SendAsync(new CommitModEditRequest(modId));
        Assert.Equal(HttpStatusCode.OK, commitResponse.StatusCode);

        return await ApiTestHost.ReadJsonAsync<Mod>(commitResponse);
    }

    private static async Task StartEditAsync(ApiTestHost host, Guid modId, ModEditStart start)
    {
        using HttpResponseMessage response = await host.SendAsync(new StartModEditRequest(modId, start));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private static async Task UploadFileAsync(ApiTestHost host, Guid modId, string path, byte[] content)
    {
        using HttpResponseMessage response = await host.SendAsync(new UploadModEditFileRequest(modId, path, new MemoryStream(content)));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        ModEditFile file = await ApiTestHost.ReadJsonAsync<ModEditFile>(response);
        Assert.Equal(TestMod.HashOf(content), file.ContentHash);
        Assert.Equal(content.Length, file.ContentLength);
    }

    private static async Task<byte[]> DownloadFileAsync(ApiTestHost host, Guid modId, Guid fileId)
    {
        using HttpResponseMessage response = await host.SendAsync(new GetModFileRequest(modId, fileId));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);
    }

    private static async Task<byte[]> DownloadPreviewAsync(ApiTestHost host, Guid modId)
    {
        using HttpResponseMessage response = await host.SendAsync(new GetModPreviewRequest(modId));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);
    }
}
