using System.Net;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests.Edits;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Edits;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Api.Tests.Edits;

public sealed class EditUnusedFileTests
{
    private const string NotePath = "notes/readme.txt";
    private const string ImagePath = "p.png";
    private const string AddedPath = "extra/credits.txt";

    [Fact]
    public async Task AddsReplacesAndRemovesUnusedFilesAndKeepsTheOthers()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        const string KeptPath = "kept.txt";
        TestMod testMod = TestMod.Factory.Create("Mod with notes", unusedFilePaths: [NotePath, ImagePath, KeptPath]);
        Mod mod = await testMod.UploadAndCommitAsync(host);
        Dictionary<string, byte[]> uploads = new Dictionary<string, byte[]>
        {
            [NotePath] = [1, 2, 3, 4],
            [AddedPath] = [5, 6, 7]
        };
        ModEditStart start = CreateStartKeepingEverything(mod);
        start.Name = "Renamed mod with notes";
        start.RemovedUnusedFilePaths = [ImagePath];
        start.UploadedUnusedFilePaths = uploads.Keys.ToList();

        await StartEditAsync(host, mod.Id, start);
        foreach ((string path, byte[] content) in uploads)
        {
            using HttpResponseMessage uploadResponse = await host.SendAsync(new UploadModEditUnusedFileRequest(mod.Id, path, new MemoryStream(content)));
            ModEditUnusedFile uploadedFile = await ApiTestHost.ReadJsonAsync<ModEditUnusedFile>(uploadResponse);

            Assert.Equal(HttpStatusCode.OK, uploadResponse.StatusCode);
            Assert.Equal(TestMod.HashOf(content), uploadedFile.ContentHash);
        }

        using HttpResponseMessage commitResponse = await host.SendAsync(new CommitModEditRequest(mod.Id));
        Mod editedMod = await ApiTestHost.ReadJsonAsync<Mod>(commitResponse);

        Assert.Equal(HttpStatusCode.OK, commitResponse.StatusCode);
        Assert.Equal([AddedPath, KeptPath, NotePath], editedMod.UnusedFiles.Select(file => file.Path).Order());
        ModUnusedFile keptFile = Assert.Single(editedMod.UnusedFiles, file => file.Path == KeptPath);
        Assert.Equal(mod.UnusedFiles.Single(file => file.Path == KeptPath).Id, keptFile.Id);
        Assert.Equal(testMod.UnusedFiles[KeptPath], await DownloadUnusedFileAsync(host, mod.Id, keptFile.Id, cancellationToken));
        foreach ((string path, byte[] content) in uploads)
        {
            ModUnusedFile file = Assert.Single(editedMod.UnusedFiles, unusedFile => unusedFile.Path == path);
            Assert.Equal(TestMod.HashOf(content), file.ContentHash);
            Assert.Equal(content.Length, file.ContentLength);
            Assert.Equal(content, await DownloadUnusedFileAsync(host, mod.Id, file.Id, cancellationToken));
        }

        string modDirectory = host.GetModDirectory(mod.Id, start.Name);
        Assert.False(File.Exists(Path.Combine(modDirectory, ModDirectoryNames.UnusedDirectoryName, ImagePath)));
        Assert.False(Directory.Exists(Path.Combine(modDirectory, ModDirectoryNames.EditDirectoryName)));
    }

    [Fact]
    public async Task RefusesTheCommitWhileAnUploadedUnusedFileIsMissingAndNamesIt()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Mod waiting for a note").UploadAndCommitAsync(host);
        ModEditStart start = CreateStartKeepingEverything(mod);
        start.UploadedUnusedFilePaths = [AddedPath];
        await StartEditAsync(host, mod.Id, start);

        using HttpResponseMessage response = await host.SendAsync(new CommitModEditRequest(mod.Id));
        string problem = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains(AddedPath, problem);
        Assert.Empty(Assert.Single(await host.GetModsAsync()).UnusedFiles);
    }

    [Fact]
    public async Task RefusesAnUnusedFileTheEditDidNotAnnounce()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Mod with one new note").UploadAndCommitAsync(host);
        ModEditStart start = CreateStartKeepingEverything(mod);
        start.UploadedUnusedFilePaths = [AddedPath];
        await StartEditAsync(host, mod.Id, start);

        using HttpResponseMessage response = await host.SendAsync(new UploadModEditUnusedFileRequest(mod.Id, "other.txt", new MemoryStream([1, 2, 3])));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RefusesAnEditRemovingAnUnusedFileTheModDoesNotHave()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Mod with a note", unusedFilePaths: [NotePath]).UploadAndCommitAsync(host);
        ModEditStart start = CreateStartKeepingEverything(mod);
        start.RemovedUnusedFilePaths = ["not/in/the/mod.txt"];

        using HttpResponseMessage response = await host.SendAsync(new StartModEditRequest(mod.Id, start));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RefusesAnEditThatRemovesAndUploadsTheSameUnusedFile()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Mod with a note to change", unusedFilePaths: [NotePath]).UploadAndCommitAsync(host);
        ModEditStart start = CreateStartKeepingEverything(mod);
        start.RemovedUnusedFilePaths = [NotePath];
        start.UploadedUnusedFilePaths = [NotePath];

        using HttpResponseMessage response = await host.SendAsync(new StartModEditRequest(mod.Id, start));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("../outside.txt")]
    [InlineData("C:/readme.txt")]
    [InlineData("")]
    public async Task RefusesAnEditUploadingAnUnusedFileThatWouldLeaveItsDirectory(string path)
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Mod with a bad new note").UploadAndCommitAsync(host);
        ModEditStart start = CreateStartKeepingEverything(mod);
        start.UploadedUnusedFilePaths = [path];

        using HttpResponseMessage response = await host.SendAsync(new StartModEditRequest(mod.Id, start));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RefusesAnEditUploadingAnUnusedFileTwice()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Mod with a new note twice").UploadAndCommitAsync(host);
        ModEditStart start = CreateStartKeepingEverything(mod);
        start.UploadedUnusedFilePaths = ["readme.txt", "README.txt"];

        using HttpResponseMessage response = await host.SendAsync(new StartModEditRequest(mod.Id, start));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // The mod as it is, keeping every file and unused file: each test changes what it is about.
    private static ModEditStart CreateStartKeepingEverything(Mod mod) =>
        new ModEditStart
        {
            Name = mod.Name,
            Category = mod.Category,
            KeptFilePaths = mod.Files.Select(file => file.TargetPath).ToList()
        };

    private static async Task StartEditAsync(ApiTestHost host, Guid modId, ModEditStart start)
    {
        using HttpResponseMessage response = await host.SendAsync(new StartModEditRequest(modId, start));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private static async Task<byte[]> DownloadUnusedFileAsync(ApiTestHost host, Guid modId, Guid fileId, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await host.SendAsync(new GetModUnusedFileRequest(modId, fileId));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await response.Content.ReadAsByteArrayAsync(cancellationToken);
    }
}
