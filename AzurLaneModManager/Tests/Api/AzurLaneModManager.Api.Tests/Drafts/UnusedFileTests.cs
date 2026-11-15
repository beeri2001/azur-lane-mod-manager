using System.Net;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests.Drafts;
using AzurLaneModManager.ApiContract.Requests.Edits;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Edits;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Api.Tests.Drafts;

public sealed class UnusedFileTests
{
    private const string NotePath = "notes/readme.txt";
    private const string ImagePath = "p.png";

    [Fact]
    public async Task CommitsADraftWithItsUnusedFilesInTheirOwnDirectoryAndGivesThemBack()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        TestMod testMod = TestMod.Factory.Create("Mod with notes", unusedFilePaths: [NotePath, ImagePath]);

        Mod mod = await testMod.UploadAndCommitAsync(host);
        ModUnusedFile note = Assert.Single(mod.UnusedFiles, file => file.Path == NotePath);
        using HttpResponseMessage noteResponse = await host.SendAsync(new GetModUnusedFileRequest(mod.Id, note.Id));
        byte[] noteContent = await noteResponse.Content.ReadAsByteArrayAsync(cancellationToken);
        Mod storedMod = Assert.Single(await host.GetModsAsync());

        Assert.Equal(2, mod.UnusedFiles.Count);
        Assert.Equal(TestMod.HashOf(testMod.UnusedFiles[NotePath]), note.ContentHash);
        Assert.Equal(testMod.UnusedFiles[NotePath].Length, note.ContentLength);
        Assert.Equal(HttpStatusCode.OK, noteResponse.StatusCode);
        Assert.Equal(testMod.UnusedFiles[NotePath], noteContent);
        Assert.Equal(2, storedMod.UnusedFiles.Count);
        string modDirectory = host.GetModDirectory(mod.Id, testMod.Start.Name);
        Assert.True(File.Exists(Path.Combine(modDirectory, ModDirectoryNames.UnusedDirectoryName, "notes", "readme.txt")));
        Assert.True(File.Exists(Path.Combine(modDirectory, ModDirectoryNames.UnusedDirectoryName, ImagePath)));
    }

    [Fact]
    public async Task AnswersNotFoundForAnUnusedFileTheModDoesNotHave()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Mod without notes").UploadAndCommitAsync(host);

        using HttpResponseMessage unknownFileResponse = await host.SendAsync(new GetModUnusedFileRequest(mod.Id, Guid.NewGuid()));
        using HttpResponseMessage gameFileResponse = await host.SendAsync(new GetModUnusedFileRequest(mod.Id, mod.Files[0].Id));

        Assert.Equal(HttpStatusCode.NotFound, unknownFileResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, gameFileResponse.StatusCode);
    }

    [Fact]
    public async Task RefusesADraftWithAnUnusedFileMissingAndNamesTheFile()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Mod missing a note", unusedFilePaths: [NotePath, ImagePath]);
        Guid modId = await testMod.StartDraftAsync(host);
        foreach (string targetPath in testMod.Files.Keys)
        {
            using HttpResponseMessage uploadResponse = await testMod.UploadFileAsync(host, modId, targetPath);
        }

        using HttpResponseMessage imageResponse = await testMod.UploadUnusedFileAsync(host, modId, ImagePath);
        using HttpResponseMessage response = await host.SendAsync(new CommitModDraftRequest(modId));
        string problem = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, imageResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains(NotePath, problem);
    }

    [Fact]
    public async Task RefusesAnUnusedFileTheDraftDidNotAnnounce()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Mod with one note", unusedFilePaths: [NotePath]);
        Guid modId = await testMod.StartDraftAsync(host);

        using HttpResponseMessage response = await host.SendAsync(new UploadModDraftUnusedFileRequest(modId, "other.txt", new MemoryStream([1, 2, 3])));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("../outside.txt")]
    [InlineData("C:/readme.txt")]
    [InlineData("")]
    public async Task RefusesADraftAnnouncingAnUnusedFileThatWouldLeaveItsDirectory(string path)
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Mod with a bad path");
        testMod.Start.UnusedFilePaths = [path];

        using HttpResponseMessage response = await host.SendAsync(new StartModDraftRequest(Guid.NewGuid(), testMod.Start));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RefusesADraftAnnouncingAnUnusedFileTwice()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Mod with a note twice");
        testMod.Start.UnusedFilePaths = ["readme.txt", "README.txt"];

        using HttpResponseMessage response = await host.SendAsync(new StartModDraftRequest(Guid.NewGuid(), testMod.Start));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RefusesADraftAnnouncingAGameFileInTheUnusedDirectory()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Mod with a game file in unused");
        testMod.Start.FilePaths = ["AssetBundles/unused/readme.txt"];

        using HttpResponseMessage response = await host.SendAsync(new StartModDraftRequest(Guid.NewGuid(), testMod.Start));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AnEditThatChangesOnlyTheDetailsKeepsTheUnusedFiles()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Mod to rename", unusedFilePaths: [NotePath]);
        Mod mod = await testMod.UploadAndCommitAsync(host);
        ModEditStart start = new ModEditStart
        {
            Name = "Renamed mod",
            Category = mod.Category,
            KeptFilePaths = mod.Files.Select(file => file.TargetPath).ToList()
        };

        using HttpResponseMessage startResponse = await host.SendAsync(new StartModEditRequest(mod.Id, start));
        using HttpResponseMessage commitResponse = await host.SendAsync(new CommitModEditRequest(mod.Id));
        Mod editedMod = await ApiTestHost.ReadJsonAsync<Mod>(commitResponse);
        ModUnusedFile note = Assert.Single(editedMod.UnusedFiles);
        using HttpResponseMessage noteResponse = await host.SendAsync(new GetModUnusedFileRequest(mod.Id, note.Id));

        Assert.Equal(HttpStatusCode.OK, commitResponse.StatusCode);
        Assert.Equal(mod.UnusedFiles[0].Id, note.Id);
        Assert.Equal(testMod.UnusedFiles[NotePath], await noteResponse.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ACopyOfTheModHasItsUnusedFiles()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Original with notes", unusedFilePaths: [NotePath]);
        Mod mod = await testMod.UploadAndCommitAsync(host);

        using HttpResponseMessage response = await host.SendAsync(new DuplicateModRequest(mod.Id, new ModDuplicate { Name = "Copy with notes" }));
        Mod copy = await ApiTestHost.ReadJsonAsync<Mod>(response);
        ModUnusedFile note = Assert.Single(copy.UnusedFiles);
        using HttpResponseMessage noteResponse = await host.SendAsync(new GetModUnusedFileRequest(copy.Id, note.Id));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotEqual(mod.UnusedFiles[0].Id, note.Id);
        Assert.Equal(NotePath, note.Path);
        Assert.Equal(testMod.UnusedFiles[NotePath], await noteResponse.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AChangeOfTheDraftDeletesWhatArrivedForAnUnusedFileNoLongerAnnounced()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Mod dropping a note", unusedFilePaths: [NotePath, ImagePath]);
        Guid modId = await testMod.StartDraftAsync(host);
        foreach (string targetPath in testMod.Files.Keys)
        {
            using HttpResponseMessage uploadResponse = await testMod.UploadFileAsync(host, modId, targetPath);
        }

        foreach (string path in testMod.UnusedFiles.Keys)
        {
            using HttpResponseMessage uploadResponse = await testMod.UploadUnusedFileAsync(host, modId, path);
        }

        testMod.Start.UnusedFilePaths = [ImagePath];
        using HttpResponseMessage updateResponse = await host.SendAsync(new UpdateModDraftRequest(modId, testMod.Start));
        using HttpResponseMessage commitResponse = await host.SendAsync(new CommitModDraftRequest(modId));
        Mod mod = await ApiTestHost.ReadJsonAsync<Mod>(commitResponse);

        Assert.Equal(HttpStatusCode.NoContent, updateResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Created, commitResponse.StatusCode);
        Assert.Equal([ImagePath], mod.UnusedFiles.Select(file => file.Path));
        string modDirectory = host.GetModDirectory(modId, testMod.Start.Name);
        Assert.False(File.Exists(Path.Combine(modDirectory, ModDirectoryNames.UnusedDirectoryName, "notes", "readme.txt")));
        Assert.True(File.Exists(Path.Combine(modDirectory, ModDirectoryNames.UnusedDirectoryName, ImagePath)));
    }
}
