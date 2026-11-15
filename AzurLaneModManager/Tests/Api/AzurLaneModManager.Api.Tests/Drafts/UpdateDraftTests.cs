using System.Net;
using AzurLaneModManager.Api.Drafts;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests.Drafts;
using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;
using AzurLaneModManager.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Api.Tests.Drafts;

public sealed class UpdateDraftTests
{
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(30);

    private readonly ModDirectoryLayout _modDirectoryLayout = new ModDirectoryLayout();

    [Fact]
    public async Task KeepsWhatArrivedForAFileStillAnnouncedAndRenamesItsDirectory()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Old name", fileCount: 2);
        Guid modId = await testMod.StartDraftAsync(host);
        string[] targetPaths = testMod.Files.Keys.ToArray();
        string keptPath = targetPaths[0];
        string newPath = "AssetBundles/painting/added_file";
        using HttpResponseMessage uploadResponse = await testMod.UploadFileAsync(host, modId, keptPath);

        ModDraftStart changedStart = CopyStart(testMod.Start, "New name", [keptPath, newPath]);
        using HttpResponseMessage updateResponse = await host.SendAsync(new UpdateModDraftRequest(modId, changedStart));
        ModDraft draft = Assert.Single(await host.GetDraftsAsync());

        Assert.Equal(HttpStatusCode.NoContent, updateResponse.StatusCode);
        Assert.Equal("New name", draft.Name);
        Assert.Equal(new[] { keptPath, newPath }.Order(), draft.Files.Select(file => file.TargetPath).Order());
        ModDraftFile keptFile = Assert.Single(draft.Files, file => file.IsReceived);
        Assert.Equal(keptPath, keptFile.TargetPath);
        Assert.Equal(TestMod.HashOf(testMod.Files[keptPath]), keptFile.ContentHash);
        string renamedDirectory = host.GetModDirectory(modId, "New name");
        Assert.True(File.Exists(Path.Combine(renamedDirectory, _modDirectoryLayout.GetRelativeFilePath(keptPath))));
        Assert.False(Directory.Exists(host.GetModDirectory(modId, "Old name")));
    }

    [Fact]
    public async Task DeletesWhatArrivedForAFileNoLongerAnnouncedAndCommitsWithoutIt()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Shrinking mod", fileCount: 2);
        Guid modId = await testMod.StartDraftAsync(host);
        string[] targetPaths = testMod.Files.Keys.ToArray();
        foreach (string targetPath in targetPaths)
        {
            using HttpResponseMessage uploadResponse = await testMod.UploadFileAsync(host, modId, targetPath);
        }

        ModDraftStart changedStart = CopyStart(testMod.Start, testMod.Start.Name, [targetPaths[0]]);
        using HttpResponseMessage updateResponse = await host.SendAsync(new UpdateModDraftRequest(modId, changedStart));
        using HttpResponseMessage commitResponse = await host.SendAsync(new CommitModDraftRequest(modId));
        Mod mod = await ApiTestHost.ReadJsonAsync<Mod>(commitResponse);

        Assert.Equal(HttpStatusCode.NoContent, updateResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Created, commitResponse.StatusCode);
        Assert.Equal([targetPaths[0]], mod.Files.Select(file => file.TargetPath));
        string modDirectory = host.GetModDirectory(modId, testMod.Start.Name);
        Assert.False(File.Exists(Path.Combine(modDirectory, _modDirectoryLayout.GetRelativeFilePath(targetPaths[1]))));
    }

    [Fact]
    public async Task DropsAPreviewItNoLongerAnnounces()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Mod without its preview", fileCount: 1, preview: TestMod.PngImage);
        Guid modId = await testMod.StartDraftAsync(host);
        string targetPath = testMod.Files.Keys.Single();
        using HttpResponseMessage uploadResponse = await testMod.UploadFileAsync(host, modId, targetPath);
        using HttpResponseMessage previewResponse = await host.SendAsync(new UploadModDraftPreviewRequest(modId, new MemoryStream(TestMod.PngImage)));

        ModDraftStart changedStart = CopyStart(testMod.Start, testMod.Start.Name, [targetPath]);
        changedStart.HasPreviewImage = false;
        using HttpResponseMessage updateResponse = await host.SendAsync(new UpdateModDraftRequest(modId, changedStart));
        ModDraft draft = Assert.Single(await host.GetDraftsAsync());
        using HttpResponseMessage commitResponse = await host.SendAsync(new CommitModDraftRequest(modId));
        Mod mod = await ApiTestHost.ReadJsonAsync<Mod>(commitResponse);

        Assert.Equal(HttpStatusCode.NoContent, updateResponse.StatusCode);
        Assert.False(draft.ExpectsPreview);
        Assert.False(draft.PreviewReceived);
        Assert.Equal(HttpStatusCode.Created, commitResponse.StatusCode);
        Assert.False(mod.HasPreviewImage);
        Assert.Null(_modDirectoryLayout.FindPreview(host.GetModDirectory(modId, testMod.Start.Name)));
    }

    [Fact]
    public async Task RefusesANameAModOrAnotherDraftHas()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        await TestMod.Factory.Create("Committed mod").UploadAndCommitAsync(host);
        await TestMod.Factory.Create("Other draft").StartDraftAsync(host);
        TestMod testMod = TestMod.Factory.Create("Renamed draft");
        Guid modId = await testMod.StartDraftAsync(host);
        List<string> filePaths = testMod.Files.Keys.ToList();

        using HttpResponseMessage modNameResponse = await host.SendAsync(new UpdateModDraftRequest(modId, CopyStart(testMod.Start, "Committed mod", filePaths)));
        using HttpResponseMessage draftNameResponse = await host.SendAsync(new UpdateModDraftRequest(modId, CopyStart(testMod.Start, "Other draft", filePaths)));
        using HttpResponseMessage ownNameResponse = await host.SendAsync(new UpdateModDraftRequest(modId, CopyStart(testMod.Start, "Renamed draft", filePaths)));

        Assert.Equal(HttpStatusCode.Conflict, modNameResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, draftNameResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, ownNameResponse.StatusCode);
    }

    [Fact]
    public async Task RefusesAChangeWhileAFileIsStillBeingReceived()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        ModDraftService drafts = host.Services.GetRequiredService<ModDraftService>();
        TestMod testMod = TestMod.Factory.Create("Mod being received", fileCount: 1);
        Guid modId = await testMod.StartDraftAsync(host);
        string targetPath = testMod.Files.Keys.Single();
        ModDraftStart changedStart = CopyStart(testMod.Start, "Renamed while received", [targetPath]);
        await using GatedStream file = new GatedStream(testMod.Files[targetPath]);

        Task<ModDraftFile> receiving = drafts.SaveFileAsync(modId, targetPath, file, cancellationToken);
        await file.ReadingStarted.WaitAsync(WaitTimeout, cancellationToken);
        ModDraftException refusal = await Assert.ThrowsAsync<ModDraftException>(UpdateAsync);
        file.GoOn();
        await receiving.WaitAsync(WaitTimeout, cancellationToken);
        await UpdateAsync();

        Assert.Equal(ModDraftRefusal.FileArriving, refusal.Refusal);
        ModDraft draft = Assert.Single(await host.GetDraftsAsync());
        Assert.Equal("Renamed while received", draft.Name);
        Assert.True(File.Exists(Path.Combine(host.GetModDirectory(modId, draft.Name), _modDirectoryLayout.GetRelativeFilePath(targetPath))));

        Task UpdateAsync() =>
            drafts.UpdateAsync(modId, changedStart, cancellationToken);
    }

    [Fact]
    public async Task AnswersNotFoundForADraftThatDoesNotExist()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Never started");

        using HttpResponseMessage response = await host.SendAsync(new UpdateModDraftRequest(Guid.NewGuid(), testMod.Start));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ChangesTheShipsOfTheDraftAndTheCommittedModHasThem()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Loading screen", fileCount: 1);
        testMod.Start.ShipOrCharacterIds = [TestShips.Takao];
        Guid modId = await testMod.StartDraftAsync(host);
        ModDraftStart changedStart = CopyStart(testMod.Start, testMod.Start.Name, testMod.Start.FilePaths);
        changedStart.ShipOrCharacterIds = [TestShips.Atago, TestShips.Belfast];

        using HttpResponseMessage updateResponse = await host.SendAsync(new UpdateModDraftRequest(modId, changedStart));
        ModDraft draft = Assert.Single(await host.GetDraftsAsync());
        using HttpResponseMessage uploadResponse = await testMod.UploadFileAsync(host, modId, testMod.Files.Keys.Single());
        using HttpResponseMessage commitResponse = await host.SendAsync(new CommitModDraftRequest(modId));

        Assert.Equal(HttpStatusCode.NoContent, updateResponse.StatusCode);
        Assert.Equal([TestShips.Atago, TestShips.Belfast], draft.ShipOrCharacterIds);
        Assert.Equal(HttpStatusCode.Created, commitResponse.StatusCode);
        Assert.Equal([TestShips.Atago, TestShips.Belfast], Assert.Single(await host.GetModsAsync()).ShipOrCharacterIds);
    }

    // The same details as a test mod's start, with another name and other files.
    private static ModDraftStart CopyStart(ModDraftStart start, string name, List<string> filePaths) =>
        new ModDraftStart
        {
            Name = name,
            Category = start.Category,
            FilePaths = filePaths,
            HasPreviewImage = start.HasPreviewImage,
            HasCardImage = start.HasCardImage
        };
}
