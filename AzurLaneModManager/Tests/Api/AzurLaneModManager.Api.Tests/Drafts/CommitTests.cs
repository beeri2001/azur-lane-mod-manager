using System.Net;
using AzurLaneModManager.Api.Drafts;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests.Drafts;
using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Data;
using AzurLaneModManager.Mods.Drafts;
using AzurLaneModManager.Mods.Previews;
using AzurLaneModManager.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Api.Tests.Drafts;

public sealed class CommitTests
{
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(30);

    private readonly ModDirectoryLayout _modDirectoryLayout = new ModDirectoryLayout();

    [Fact]
    public async Task RefusesADraftWithAFileMissingAndNamesTheFile()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Mod missing a file");
        Guid modId = await testMod.StartDraftAsync(host);
        string[] targetPaths = testMod.Files.Keys.ToArray();
        using HttpResponseMessage uploadResponse = await testMod.UploadFileAsync(host, modId, targetPaths[0]);

        using HttpResponseMessage response = await host.SendAsync(new CommitModDraftRequest(modId));
        string problem = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains(targetPaths[1], problem);
    }

    [Fact]
    public async Task RefusesADraftWithTheAnnouncedPreviewMissingAndSaysSo()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Mod missing its preview", fileCount: 1, preview: TestMod.PngImage);
        Guid modId = await testMod.StartDraftAsync(host);
        using HttpResponseMessage uploadResponse = await testMod.UploadFileAsync(host, modId, testMod.Files.Keys.Single());

        using HttpResponseMessage response = await host.SendAsync(new CommitModDraftRequest(modId));
        string problem = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("preview", problem);
    }

    // A change of the draft's details that failed halfway can leave the library without what the database says arrived.
    [Fact]
    public async Task RefusesADraftWhoseReceivedFileIsGoneFromTheLibraryAndNamesTheFile()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Mod losing a file");
        Guid modId = await testMod.StartDraftAsync(host);
        string[] targetPaths = testMod.Files.Keys.ToArray();
        foreach (string targetPath in targetPaths)
        {
            using HttpResponseMessage uploadResponse = await testMod.UploadFileAsync(host, modId, targetPath);
        }

        File.Delete(Path.Combine(host.GetModDirectory(modId, testMod.Start.Name), _modDirectoryLayout.GetRelativeFilePath(targetPaths[1])));
        using HttpResponseMessage response = await host.SendAsync(new CommitModDraftRequest(modId));
        string problem = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains(targetPaths[1], problem);
        Assert.Single(await host.GetDraftsAsync());
    }

    [Fact]
    public async Task CommitsACompleteDraftAfterWhichTheDraftTakesNoMoreRequests()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Complete mod");

        Mod mod = await testMod.UploadAndCommitAsync(host);
        using HttpResponseMessage uploadResponse = await testMod.UploadFileAsync(host, mod.Id, testMod.Files.Keys.First());
        using HttpResponseMessage commitResponse = await host.SendAsync(new CommitModDraftRequest(mod.Id));

        Assert.Equal(HttpStatusCode.NotFound, uploadResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, commitResponse.StatusCode);
    }

    [Fact]
    public async Task AnswersNotFoundForAnUnknownDraft()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);

        using HttpResponseMessage response = await host.SendAsync(new CommitModDraftRequest(Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task MovesTheDraftIntoTheCatalogUnderTheSameId()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        Mod mod = await TestMod.Factory.Create("Moved mod").UploadAndCommitAsync(host);

        ModDraft? draft = await host.Services.GetRequiredService<ModDraftStore>().GetDraftAsync(mod.Id, cancellationToken);
        Mod? storedMod = await host.Services.GetRequiredService<ModCatalogStore>().GetModAsync(mod.Id, cancellationToken);
        Assert.Null(draft);
        Assert.NotNull(storedMod);
        Assert.Equal(2, storedMod.Files.Count);
    }

    // A mod imported from the suite's own format brings how its preview is placed.
    [Fact]
    public async Task TheModGetsThePreviewPlacementItsDraftWasStartedWith()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        TestMod testMod = TestMod.Factory.Create("Placed mod");
        testMod.Start.PreviewPlacement = new ModPreviewPlacement { CardCenterX = 0.25, CardCenterY = 0.75, CardZoom = 1.5, DetailsZoom = 2 };

        Mod mod = await testMod.UploadAndCommitAsync(host);

        Mod? storedMod = await host.Services.GetRequiredService<ModCatalogStore>().GetModAsync(mod.Id, cancellationToken);
        Assert.NotNull(storedMod);
        Assert.Equal(0.25, storedMod.PreviewPlacement.CardCenterX);
        Assert.Equal(0.75, storedMod.PreviewPlacement.CardCenterY);
        Assert.Equal(1.5, storedMod.PreviewPlacement.CardZoom);
        Assert.Equal(2, storedMod.PreviewPlacement.DetailsZoom);
    }

    [Fact]
    public async Task RefusesToCommitWhileAFileIsStillBeingReceived()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        ModDraftService drafts = host.Services.GetRequiredService<ModDraftService>();
        TestMod testMod = TestMod.Factory.Create("Mod being received");
        Guid modId = await testMod.StartDraftAsync(host);
        string[] targetPaths = testMod.Files.Keys.ToArray();
        string secondPath = targetPaths[1];
        using HttpResponseMessage firstUpload = await testMod.UploadFileAsync(host, modId, targetPaths[0]);
        await using GatedStream secondFile = new GatedStream(testMod.Files[secondPath]);

        Task<ModDraftFile> receiving = drafts.SaveFileAsync(modId, secondPath, secondFile, cancellationToken);
        await secondFile.ReadingStarted.WaitAsync(WaitTimeout, cancellationToken);
        ModDraftException refusal = await Assert.ThrowsAsync<ModDraftException>(CommitAsync);
        secondFile.GoOn();
        await receiving.WaitAsync(WaitTimeout, cancellationToken);
        Mod mod = await CommitAsync();

        Assert.Equal(ModDraftRefusal.FileArriving, refusal.Refusal);
        Assert.Equal(modId, mod.Id);

        Task<Mod> CommitAsync() =>
            drafts.CommitAsync(modId, cancellationToken);
    }
}
