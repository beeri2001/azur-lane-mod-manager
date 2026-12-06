using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests.Drafts;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.DesktopApp.Tests.Support;
using AzurLaneModManager.DesktopApp.Uploads;
using AzurLaneModManager.Events;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Reviewing;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;
using AzurLaneModManager.Mods.Previews;
using AzurLaneModManager.Progress;
using AzurLaneModManager.Tests.Support.Bundles;
using AzurLaneModManager.Tests.Support.Importing;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.DesktopApp.ModUpload.Tests;

public sealed class ModUploadServiceTests
{
    [Fact]
    public async Task UploadsReviewedModsWithTheirFilesPreviewAndCardImageAndSaysSo()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        using TemporaryDirectory data = new TemporaryDirectory();
        WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4", withPreview: true);
        WriteMod(mods.Path, "Atago - Bunny", "aidang_4", withPreview: false);
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        await using FailedUploadFixture kept = new FailedUploadFixture();
        EventBus eventBus = new EventBus(null, exception => throw exception);
        List<ModsUploaded> published = [];
        using IDisposable subscription = eventBus.Subscribe<ModsUploaded>(published.Add);
        UploadServices services = CreateServices(host, eventBus, kept);

        IReadOnlyList<ModUploadResult> results = await services.Upload.UploadAsync(CreateApi(host), PlanMods(mods.Path));
        List<Mod> catalog = await host.GetModsAsync();

        IEnumerable<string> nameQuery =
            from mod in catalog
            orderby mod.Name
            select mod.Name;

        List<string> names = nameQuery.ToList();

        Assert.All(results, result => Assert.Equal(ModUploadOutcome.Uploaded, result.Outcome));
        Assert.Equal(["Atago - Bunny", "Takao - Bunny"], names);
        Mod takao = catalog.Single(mod => mod.Name == "Takao - Bunny");
        Assert.True(takao.HasPreviewImage);
        Assert.True(takao.HasCardImage);
        Assert.False(catalog.Single(mod => mod.Name == "Atago - Bunny").HasCardImage);
        ModPreviewPlacement placement = Assert.Single(services.CardImageCreator.Placements);
        Assert.Equal((0.5, 0.5, 1.0), (placement.CardCenterX, placement.CardCenterY, placement.CardZoom));
        Assert.Equal(["AssetBundles/painting/gaoxiong_4"], takao.Files.Select(file => file.TargetPath));
        Assert.Same(results, Assert.Single(published).Results);
    }

    [Fact]
    public async Task UploadsTheUnusedFilesInTheModsDirectory()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        using TemporaryDirectory data = new TemporaryDirectory();
        WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4", withPreview: true);
        File.WriteAllText(Path.Combine(mods.Path, "Takao - Bunny", "readme.txt"), "a note");
        Directory.CreateDirectory(Path.Combine(mods.Path, "Takao - Bunny", "screens"));
        File.WriteAllBytes(Path.Combine(mods.Path, "Takao - Bunny", "screens", "1.png"), [1, 2, 3]);
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        await using FailedUploadFixture kept = new FailedUploadFixture();
        UploadServices services = CreateServices(host, new EventBus(null, exception => throw exception), kept);

        IReadOnlyList<ModUploadResult> results = await services.Upload.UploadAsync(CreateApi(host), PlanMods(mods.Path));

        Assert.Equal(ModUploadOutcome.Uploaded, Assert.Single(results).Outcome);
        Mod takao = Assert.Single(await host.GetModsAsync());
        Assert.Equal(["readme.txt", "screens/1.png"], takao.UnusedFiles.Select(file => file.Path).Order());
        ModUnusedFile screenshot = takao.UnusedFiles.Single(file => file.Path == "screens/1.png");
        using HttpResponseMessage response = await host.SendAsync(new GetModUnusedFileRequest(takao.Id, screenshot.Id));
        Assert.Equal([1, 2, 3], await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task LeavesOutTheUnusedFilesTheUserDoesNotKeep()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        using TemporaryDirectory data = new TemporaryDirectory();
        WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4", withPreview: false);
        File.WriteAllText(Path.Combine(mods.Path, "Takao - Bunny", "readme.txt"), "a note");
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        await using FailedUploadFixture kept = new FailedUploadFixture();
        UploadServices services = CreateServices(host, new EventBus(null, exception => throw exception), kept);
        ReviewedMod reviewedMod = Assert.Single(PlanMods(mods.Path));
        reviewedMod.KeepsUnusedFiles = false;

        IReadOnlyList<ModUploadResult> results = await services.Upload.UploadAsync(CreateApi(host), [reviewedMod]);

        Assert.Equal(ModUploadOutcome.Uploaded, Assert.Single(results).Outcome);
        Assert.Empty(Assert.Single(await host.GetModsAsync()).UnusedFiles);
    }

    // A mod imported from the suite's own format brings how its preview is placed.
    [Fact]
    public async Task MakesTheCardImageAtTheDraftsPlacementAndTheModKeepsIt()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        using TemporaryDirectory data = new TemporaryDirectory();
        WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4", withPreview: true);
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        await using FailedUploadFixture kept = new FailedUploadFixture();
        UploadServices services = CreateServices(host, new EventBus(null, exception => throw exception), kept);
        ReviewedMod reviewedMod = Assert.Single(PlanMods(mods.Path));
        reviewedMod.Draft.PreviewPlacement = new ModPreviewPlacement { CardCenterX = 0.25, CardCenterY = 0.75, CardZoom = 1.5, DetailsZoom = 2 };

        IReadOnlyList<ModUploadResult> results = await services.Upload.UploadAsync(CreateApi(host), [reviewedMod]);

        Assert.Equal(ModUploadOutcome.Uploaded, Assert.Single(results).Outcome);
        ModPreviewPlacement cardPlacement = Assert.Single(services.CardImageCreator.Placements);
        Assert.Equal((0.25, 0.75, 1.5), (cardPlacement.CardCenterX, cardPlacement.CardCenterY, cardPlacement.CardZoom));
        ModPreviewPlacement modPlacement = Assert.Single(await host.GetModsAsync()).PreviewPlacement;
        Assert.Equal((0.25, 0.75, 1.5, 2.0), (modPlacement.CardCenterX, modPlacement.CardCenterY, modPlacement.CardZoom, modPlacement.DetailsZoom));
    }

    [Fact]
    public async Task UploadsAModWhosePreviewMakesNoCardImageWithoutOne()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        using TemporaryDirectory data = new TemporaryDirectory();
        WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4", withPreview: true);
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        await using FailedUploadFixture kept = new FailedUploadFixture();
        UploadServices services = CreateServices(host, new EventBus(null, exception => throw exception), kept);
        services.CardImageCreator.CreatesNone = true;

        IReadOnlyList<ModUploadResult> results = await services.Upload.UploadAsync(CreateApi(host), PlanMods(mods.Path));

        Assert.Equal(ModUploadOutcome.Uploaded, Assert.Single(results).Outcome);
        Mod takao = Assert.Single(await host.GetModsAsync());
        Assert.True(takao.HasPreviewImage);
        Assert.False(takao.HasCardImage);
    }

    [Fact]
    public async Task ReportsATakenNameAndStillUploadsTheOtherMods()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        using TemporaryDirectory data = new TemporaryDirectory();
        WriteMod(mods.Path, "Atago - Bunny", "aidang_4", withPreview: false);
        WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4", withPreview: false);
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        await using FailedUploadFixture kept = new FailedUploadFixture();
        await TestMod.Factory.Create("Atago - Bunny").UploadAndCommitAsync(host);
        UploadServices services = CreateServices(host, new EventBus(null, exception => throw exception), kept);

        IReadOnlyList<ModUploadResult> results = await services.Upload.UploadAsync(CreateApi(host), PlanMods(mods.Path));

        Assert.Equal([ModUploadOutcome.NameTaken, ModUploadOutcome.Uploaded], results.Select(result => result.Outcome));
        Assert.Equal(2, (await host.GetModsAsync()).Count);
    }

    [Fact]
    public async Task AFileThatIsGoneKeepsTheDraftWithTheFailedMod()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        using TemporaryDirectory data = new TemporaryDirectory();
        string bundlePath = WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4", withPreview: false);
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        await using FailedUploadFixture kept = new FailedUploadFixture();
        UploadServices services = CreateServices(host, new EventBus(null, exception => throw exception), kept);
        IReadOnlyList<ReviewedMod> reviewedMods = PlanMods(mods.Path);
        File.Delete(bundlePath);

        IReadOnlyList<ModUploadResult> results = await services.Upload.UploadAsync(CreateApi(host), reviewedMods);

        Assert.Equal(ModUploadOutcome.FileUnreadable, Assert.Single(results).Outcome);
        Assert.Empty(await host.GetModsAsync());
        ModDraft draft = Assert.Single(await host.GetDraftsAsync());
        Assert.Equal(draft.Id, Assert.Single(await services.FailedUploads.GetFailedUploadsAsync()).LeftDraftId);
        Assert.Empty(await services.Unfinished.GetUnfinishedUploadsAsync(CreateApi(host)));
    }

    [Fact]
    public async Task KeepsAFailedModWithItsEditsAfterARestart()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        using TemporaryDirectory data = new TemporaryDirectory();
        string bundlePath = WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4", withPreview: true);
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        await using FailedUploadFixture kept = new FailedUploadFixture();
        UploadServices services = CreateServices(host, new EventBus(null, exception => throw exception), kept);
        ReviewedMod reviewedMod = Assert.Single(PlanMods(mods.Path));
        reviewedMod.Draft.Name = "Takao - Renamed";
        reviewedMod.Draft.ShipOrCharacterIds = [TestShips.Takao];
        reviewedMod.Draft.PreviewPlacement = new ModPreviewPlacement { CardCenterX = 0.25, DetailsZoom = 2 };
        File.Delete(bundlePath);

        await services.Upload.UploadAsync(CreateApi(host), [reviewedMod]);
        FailedUpload failedUpload = Assert.Single(await kept.CreateStore().GetFailedUploadsAsync(TestContext.Current.CancellationToken));
        ReviewedMod restored = failedUpload.Restore();

        Assert.Equal(ModUploadOutcome.FileUnreadable, failedUpload.Outcome);
        Assert.Equal(Assert.Single(await host.GetDraftsAsync()).Id, failedUpload.LeftDraftId);
        Assert.Equal(reviewedMod.ProposedMod.Id, restored.ProposedMod.Id);
        Assert.Equal("Takao - Renamed", restored.Draft.Name);
        Assert.Equal([TestShips.Takao], restored.Draft.ShipOrCharacterIds);
        Assert.Equal((0.25, 2.0), (restored.Draft.PreviewPlacement.CardCenterX, restored.Draft.PreviewPlacement.DetailsZoom));
        Assert.Equal(reviewedMod.Draft.FilePaths, restored.Draft.FilePaths);
        Assert.Equal(reviewedMod.ProposedMod.PreviewImagePath, restored.ProposedMod.PreviewImagePath);
        Assert.Equal([bundlePath], restored.Files.Select(file => file.SourcePath));
    }

    [Fact]
    public async Task KeepsAFailedModBeforeTheNextModIsUploaded()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        using TemporaryDirectory data = new TemporaryDirectory();
        string goneBundlePath = WriteMod(mods.Path, "Atago - Gone", "aidang_2", withPreview: false);
        WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4", withPreview: false);
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        await using FailedUploadFixture kept = new FailedUploadFixture();
        IReadOnlyList<FailedUpload> keptAtNextMod = [];
        int startCount = 0;
        RequestRecordingHandler recorder = new RequestRecordingHandler { BeforeSendAsync = ReadKeptAtNextModAsync };
        UploadServices services = CreateServices(host, new EventBus(null, exception => throw exception), kept, recorder);
        IEnumerable<ReviewedMod> reviewedQuery = PlanMods(mods.Path).OrderBy(mod => mod.Draft.Name, StringComparer.Ordinal);
        List<ReviewedMod> reviewedMods = reviewedQuery.ToList();
        File.Delete(goneBundlePath);

        await services.Upload.UploadAsync(CreateApi(host), reviewedMods);

        Assert.Equal(2, startCount);
        Assert.Equal("Atago - Gone", Assert.Single(keptAtNextMod).ProposedMod.ModDraft.Name);

        // The second draft that starts is the second mod's.
        async Task ReadKeptAtNextModAsync(HttpRequestMessage request)
        {
            if (request.Method != HttpMethod.Post || !request.RequestUri!.AbsolutePath.EndsWith("/draft", StringComparison.Ordinal))
                return;

            startCount++;
            if (startCount == 2)
                keptAtNextMod = await kept.CreateStore().GetFailedUploadsAsync();
        }
    }

    [Fact]
    public async Task SaysThatItUploadsOnlyWhileItDoes()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        using TemporaryDirectory data = new TemporaryDirectory();
        WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4", withPreview: false);
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        await using FailedUploadFixture kept = new FailedUploadFixture();
        UploadServices? services = null;
        List<bool> seenWhileUploading = [];
        RequestRecordingHandler recorder = new RequestRecordingHandler { BeforeSendAsync = NoteWhetherItUploads };
        services = CreateServices(host, new EventBus(null, exception => throw exception), kept, recorder);
        bool isUploadingBefore = services.Upload.IsUploading;

        await services.Upload.UploadAsync(CreateApi(host), PlanMods(mods.Path));

        Assert.False(isUploadingBefore);
        Assert.NotEmpty(seenWhileUploading);
        Assert.DoesNotContain(false, seenWhileUploading);
        Assert.False(services.Upload.IsUploading);

        Task NoteWhetherItUploads(HttpRequestMessage request)
        {
            seenWhileUploading.Add(services!.Upload.IsUploading);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task AModCheckedAgainIsUploadedAndNoLongerKept()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        using TemporaryDirectory data = new TemporaryDirectory();
        string bundlePath = WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4", withPreview: false);
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        await using FailedUploadFixture kept = new FailedUploadFixture();
        UploadServices services = CreateServices(host, new EventBus(null, exception => throw exception), kept);
        ReviewedMod reviewedMod = Assert.Single(PlanMods(mods.Path));
        reviewedMod.Draft.Name = "Takao - Renamed";
        File.Delete(bundlePath);
        await services.Upload.UploadAsync(CreateApi(host), [reviewedMod]);
        File.WriteAllBytes(bundlePath, [1, 2, 3, 4]);

        IReadOnlyList<ReviewedMod> checkedAgain = RestoreAll(await services.FailedUploads.CheckAgainAsync());
        IReadOnlyList<ModUploadResult> results = await services.Upload.UploadAsync(CreateApi(host), checkedAgain);

        Assert.Equal(ModUploadOutcome.Uploaded, Assert.Single(results).Outcome);
        Assert.Equal("Takao - Renamed", Assert.Single(await host.GetModsAsync()).Name);
        Assert.Empty(await services.FailedUploads.GetFailedUploadsAsync());
    }

    [Fact]
    public async Task AModThatFailsAgainTakesThePlaceOfItsFailedUploadWithItsNewEdits()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        using TemporaryDirectory data = new TemporaryDirectory();
        string bundlePath = WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4", withPreview: false);
        string textureBundlePath = WriteBundle(Path.GetDirectoryName(bundlePath)!, "gaoxiong_4_tex");
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        await using FailedUploadFixture kept = new FailedUploadFixture();
        UploadServices services = CreateServices(host, new EventBus(null, exception => throw exception), kept);
        ReviewedMod reviewedMod = Assert.Single(PlanMods(mods.Path));
        File.Delete(bundlePath);
        await services.Upload.UploadAsync(CreateApi(host), [reviewedMod]);

        ReviewedMod checkedAgain = Assert.Single(RestoreAll(await services.FailedUploads.CheckAgainAsync()));
        checkedAgain.Draft.Name = "Takao - Renamed";
        await services.Upload.UploadAsync(CreateApi(host), [checkedAgain]);
        FailedUpload failedAgain = Assert.Single(await kept.CreateStore().GetFailedUploadsAsync(TestContext.Current.CancellationToken));

        Assert.Equal(reviewedMod.ProposedMod.Id, failedAgain.ProposedMod.Id);
        Assert.Equal("Takao - Renamed", failedAgain.ProposedMod.ModDraft.Name);
        Assert.Equal([bundlePath, textureBundlePath], failedAgain.ProposedMod.Files.Select(file => file.SourcePath));
    }

    [Fact]
    public async Task AModBeingUploadedAgainIsNeitherListedNorCheckedAgainUntilTheUploadEnds()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        using TemporaryDirectory data = new TemporaryDirectory();
        WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4", withPreview: false);
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        await using FailedUploadFixture kept = new FailedUploadFixture();
        UploadServices services = CreateServices(host, new EventBus(null, exception => throw exception), kept);
        ReviewedMod reviewedMod = Assert.Single(PlanMods(mods.Path));
        await kept.CreateStore().SaveAsync([CreateFailedUpload(reviewedMod, null, null)], [], TestContext.Current.CancellationToken);
        IReadOnlyList<ReviewedMod> checkedAgain = RestoreAll(await services.FailedUploads.CheckAgainAsync());

        await services.FailedUploads.UploadingAsync(checkedAgain);
        IReadOnlyList<FailedUpload> listedWhileUploading = await services.FailedUploads.GetFailedUploadsAsync();
        IReadOnlyList<FailedUpload> checkedWhileUploading = await services.FailedUploads.CheckAgainAsync();
        await services.FailedUploads.KeepAsync(CreateApi(host), checkedAgain, []);

        Assert.Empty(listedWhileUploading);
        Assert.Empty(checkedWhileUploading);
        Assert.Single(await services.FailedUploads.GetFailedUploadsAsync());
    }

    [Fact]
    public async Task CheckingAgainKeepsTheDraftAFailedUploadLeft()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        using TemporaryDirectory data = new TemporaryDirectory();
        WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4", withPreview: false);
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        await using FailedUploadFixture kept = new FailedUploadFixture();
        UploadServices services = CreateServices(host, new EventBus(null, exception => throw exception), kept);
        ReviewedMod reviewedMod = Assert.Single(PlanMods(mods.Path));
        Guid leftDraftId = await StartDraftAsync(host, reviewedMod);
        await kept.CreateStore().SaveAsync([CreateFailedUpload(reviewedMod, leftDraftId, CreateApi(host).BaseUri)], [], TestContext.Current.CancellationToken);

        IReadOnlyList<FailedUpload> checkedAgain = await services.FailedUploads.CheckAgainAsync();

        Assert.Equal("Takao - Bunny", Assert.Single(checkedAgain).ProposedMod.ModDraft.Name);
        Assert.Equal(leftDraftId, Assert.Single(await host.GetDraftsAsync()).Id);
        Assert.Equal(leftDraftId, Assert.Single(await services.FailedUploads.GetFailedUploadsAsync()).LeftDraftId);
        Assert.Empty(await services.Unfinished.GetUnfinishedUploadsAsync(CreateApi(host)));
    }

    [Fact]
    public async Task CheckingAgainLeavesADraftOnAnotherModServer()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        using TemporaryDirectory data = new TemporaryDirectory();
        WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4", withPreview: false);
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        await using FailedUploadFixture kept = new FailedUploadFixture();
        UploadServices services = CreateServices(host, new EventBus(null, exception => throw exception), kept);
        ReviewedMod reviewedMod = Assert.Single(PlanMods(mods.Path));
        Guid leftDraftId = await StartDraftAsync(host, reviewedMod);
        Uri otherModServer = new Uri("http://192.0.2.1:36363/");
        await kept.CreateStore().SaveAsync([CreateFailedUpload(reviewedMod, leftDraftId, otherModServer)], [], TestContext.Current.CancellationToken);

        await services.FailedUploads.CheckAgainAsync();

        FailedUpload failedUpload = Assert.Single(await services.FailedUploads.GetFailedUploadsAsync());
        Assert.Equal(leftDraftId, failedUpload.LeftDraftId);
        Assert.Equal(otherModServer, failedUpload.LeftDraftServer);
        Assert.Single(await host.GetDraftsAsync());
    }

    [Fact]
    public async Task AModCheckedAgainGoesOnWithTheDraftItLeft()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        using TemporaryDirectory data = new TemporaryDirectory();
        WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4", withPreview: false);
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        await using FailedUploadFixture kept = new FailedUploadFixture();
        UploadServices services = CreateServices(host, new EventBus(null, exception => throw exception), kept);
        ReviewedMod reviewedMod = Assert.Single(PlanMods(mods.Path));
        Guid leftDraftId = await StartDraftAsync(host, reviewedMod);
        await kept.CreateStore().SaveAsync([CreateFailedUpload(reviewedMod, leftDraftId, CreateApi(host).BaseUri)], [], TestContext.Current.CancellationToken);

        IReadOnlyList<ReviewedMod> checkedAgain = RestoreAll(await services.FailedUploads.CheckAgainAsync());
        IReadOnlyList<ModUploadResult> results = await services.Upload.UploadAsync(CreateApi(host), checkedAgain);

        Assert.Equal(ModUploadOutcome.Uploaded, Assert.Single(results).Outcome);
        Assert.Empty(await host.GetDraftsAsync());
        Assert.Empty(await services.FailedUploads.GetFailedUploadsAsync());
    }

    [Fact]
    public async Task GoesOnWithTheLeftDraftWithTheNewDetailsSendingOnlyTheFilesMissingOrChanged()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        using TemporaryDirectory data = new TemporaryDirectory();
        string bundlePath = WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4", withPreview: true);
        string paintingDirectory = Path.GetDirectoryName(bundlePath)!;
        string changedPath = WriteBundle(paintingDirectory, "gaoxiong_4_n");
        string missingPath = WriteBundle(paintingDirectory, "gaoxiong_4_tex");
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        await using FailedUploadFixture kept = new FailedUploadFixture();
        RequestRecordingHandler recorder = new RequestRecordingHandler();
        UploadServices services = CreateServices(host, new EventBus(null, exception => throw exception), kept, recorder);
        ReviewedMod reviewedMod = Assert.Single(PlanMods(mods.Path));
        File.Delete(missingPath);
        await services.Upload.UploadAsync(CreateApi(host), [reviewedMod]);
        Guid draftId = Assert.Single(await host.GetDraftsAsync()).Id;
        byte[] changedContent = [13, 14, 15, 16];
        File.WriteAllBytes(changedPath, changedContent);
        File.WriteAllBytes(missingPath, [9, 10, 11, 12]);

        ReviewedMod checkedAgain = Assert.Single(RestoreAll(await services.FailedUploads.CheckAgainAsync()));
        checkedAgain.Draft.Name = "Takao - Renamed";
        recorder.Clear();
        IReadOnlyList<ModUploadResult> results = await services.Upload.UploadAsync(CreateApi(host), [checkedAgain]);

        Assert.Equal(ModUploadOutcome.Uploaded, Assert.Single(results).Outcome);
        Mod mod = Assert.Single(await host.GetModsAsync());
        Assert.Equal(draftId, mod.Id);
        Assert.Equal("Takao - Renamed", mod.Name);
        Assert.True(mod.HasPreviewImage);
        Assert.Equal(TestMod.HashOf(changedContent), mod.Files.Single(file => file.TargetPath == "AssetBundles/painting/gaoxiong_4_n").ContentHash);
        Assert.Equal(1, recorder.CountOf(new UpdateModDraftRequest(draftId, checkedAgain.Draft)));
        Assert.Equal(0, recorder.CountOf(new UploadModDraftFileRequest(draftId, "AssetBundles/painting/gaoxiong_4", Stream.Null)));
        Assert.Equal(1, recorder.CountOf(new UploadModDraftFileRequest(draftId, "AssetBundles/painting/gaoxiong_4_n", Stream.Null)));
        Assert.Equal(1, recorder.CountOf(new UploadModDraftFileRequest(draftId, "AssetBundles/painting/gaoxiong_4_tex", Stream.Null)));
        Assert.Equal(1, recorder.CountOf(new UploadModDraftPreviewRequest(draftId, Stream.Null)));
        Assert.Empty(await services.FailedUploads.GetFailedUploadsAsync());
    }

    // The draft may have been dropped as an unfinished upload on another PC.
    [Fact]
    public async Task StartsTheDraftAgainUnderItsIdWhenTheOneItLeftIsGone()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        using TemporaryDirectory data = new TemporaryDirectory();
        WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4", withPreview: false);
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        await using FailedUploadFixture kept = new FailedUploadFixture();
        UploadServices services = CreateServices(host, new EventBus(null, exception => throw exception), kept);
        ReviewedMod reviewedMod = Assert.Single(PlanMods(mods.Path));
        Guid goneDraftId = Guid.NewGuid();
        await kept.CreateStore().SaveAsync([CreateFailedUpload(reviewedMod, goneDraftId, CreateApi(host).BaseUri)], [], TestContext.Current.CancellationToken);

        IReadOnlyList<ReviewedMod> checkedAgain = RestoreAll(await services.FailedUploads.CheckAgainAsync());
        IReadOnlyList<ModUploadResult> results = await services.Upload.UploadAsync(CreateApi(host), checkedAgain);

        Assert.Equal(ModUploadOutcome.Uploaded, Assert.Single(results).Outcome);
        Assert.Equal(goneDraftId, Assert.Single(await host.GetModsAsync()).Id);
    }

    // The commit worked, but its answer never arrived.
    [Fact]
    public async Task CountsAModWhoseLeftDraftWasCommittedAsUploaded()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        using TemporaryDirectory data = new TemporaryDirectory();
        WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4", withPreview: false);
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        await using FailedUploadFixture kept = new FailedUploadFixture();
        UploadServices services = CreateServices(host, new EventBus(null, exception => throw exception), kept);
        ReviewedMod reviewedMod = Assert.Single(PlanMods(mods.Path));
        Mod committedMod = await TestMod.Factory.Create("Takao - Bunny").UploadAndCommitAsync(host);
        await kept.CreateStore().SaveAsync([CreateFailedUpload(reviewedMod, committedMod.Id, CreateApi(host).BaseUri)], [], TestContext.Current.CancellationToken);

        IReadOnlyList<ReviewedMod> checkedAgain = RestoreAll(await services.FailedUploads.CheckAgainAsync());
        IReadOnlyList<ModUploadResult> results = await services.Upload.UploadAsync(CreateApi(host), checkedAgain);

        Assert.Equal(ModUploadOutcome.Uploaded, Assert.Single(results).Outcome);
        Assert.Single(await host.GetModsAsync());
        Assert.Empty(await services.FailedUploads.GetFailedUploadsAsync());
    }

    [Fact]
    public async Task ForgettingAFailedUploadKeepsTheOthersWithTheirFiles()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        using TemporaryDirectory data = new TemporaryDirectory();
        WriteMod(mods.Path, "Atago - Bunny", "aidang_4", withPreview: false);
        string takaoBundlePath = WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4", withPreview: false);
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        await using FailedUploadFixture kept = new FailedUploadFixture();
        UploadServices services = CreateServices(host, new EventBus(null, exception => throw exception), kept);
        IReadOnlyList<ReviewedMod> reviewedMods = PlanMods(mods.Path);

        IEnumerable<FailedUpload> failedUploadQuery =
            from reviewedMod in reviewedMods
            select CreateFailedUpload(reviewedMod, null, null);

        List<FailedUpload> failedUploads = failedUploadQuery.ToList();
        FailedUpload atago = failedUploads.Single(failedUpload => failedUpload.ProposedMod.ModDraft.Name == "Atago - Bunny");

        await kept.CreateStore().SaveAsync(failedUploads, [], TestContext.Current.CancellationToken);
        await services.FailedUploads.ForgetAsync(atago.ProposedMod.Id);
        FailedUpload left = Assert.Single(await kept.CreateStore().GetFailedUploadsAsync(TestContext.Current.CancellationToken));

        Assert.Equal("Takao - Bunny", left.ProposedMod.ModDraft.Name);
        Assert.Equal([takaoBundlePath], left.ProposedMod.Files.Select(file => file.SourcePath));
        Assert.Equal(["AssetBundles/painting/gaoxiong_4"], left.ProposedMod.Files.Select(file => file.TargetPath));
    }

    [Fact]
    public async Task TheDraftsOfAnUploadThatRunsAreNotListedAsUnfinished()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        using TemporaryDirectory data = new TemporaryDirectory();
        WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4", withPreview: false);
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        await using FailedUploadFixture kept = new FailedUploadFixture();
        UploadServices services = CreateServices(host, new EventBus(null, exception => throw exception), kept);
        Guid draftId = await StartDraftAsync(host, Assert.Single(PlanMods(mods.Path)));

        services.Unfinished.BeginUpload(draftId);
        IReadOnlyList<ModDraft> listedWhileUploading = await services.Unfinished.GetUnfinishedUploadsAsync(CreateApi(host));
        services.Unfinished.EndUpload(draftId);
        IReadOnlyList<ModDraft> listedAfterwards = await services.Unfinished.GetUnfinishedUploadsAsync(CreateApi(host));

        Assert.Empty(listedWhileUploading);
        Assert.Equal(draftId, Assert.Single(listedAfterwards).Id);
    }

    // A mod directory with one painting bundle and, if asked, a preview image.
    // Returns the bundle's path.
    private static string WriteMod(string root, string name, string bundleName, bool withPreview)
    {
        string paintingDirectory = Path.Combine(root, name, "painting");
        Directory.CreateDirectory(paintingDirectory);
        string bundlePath = WriteBundle(paintingDirectory, bundleName);

        if (withPreview)
            File.WriteAllBytes(Path.Combine(root, name, "preview.png"), TestMod.PngImage);

        return bundlePath;
    }

    // A painting bundle in the painting directory, naming its own game path inside it as the game's bundles do.
    // Returns its path.
    private static string WriteBundle(string paintingDirectory, string bundleName) =>
        new TestBundleWriter { GamePath = $"painting/{bundleName}" }.Write(Path.Combine(paintingDirectory, bundleName));

    private static IReadOnlyList<ReviewedMod> PlanMods(string root)
    {
        ImportPlan plan = TestImportPlanner.Create().Plan(root, null, TestContext.Current.CancellationToken);

        IEnumerable<ReviewedMod> query =
            from proposedMod in plan.Mods
            select new ReviewedMod(proposedMod);

        return query.ToList();
    }

    private static IReadOnlyList<ReviewedMod> RestoreAll(IReadOnlyList<FailedUpload> failedUploads)
    {
        IEnumerable<ReviewedMod> query =
            from failedUpload in failedUploads
            select failedUpload.Restore();

        return query.ToList();
    }

    private static FailedUpload CreateFailedUpload(ReviewedMod reviewedMod, Guid? leftDraftId, Uri? leftDraftServer) =>
        new FailedUpload(reviewedMod.ProposedMod, false, ModUploadOutcome.Failed, leftDraftId, leftDraftServer, DateTime.UtcNow);

    // A draft as an upload that failed would have left it.
    // Returns its id.
    private static async Task<Guid> StartDraftAsync(ApiTestHost host, ReviewedMod reviewedMod)
    {
        Guid draftId = Guid.NewGuid();
        await new ModDraftClient(new ApiRequestSender(new FakeHttpClientFactory(host.Client))).StartAsync(CreateApi(host), draftId, reviewedMod.Draft, TestContext.Current.CancellationToken);
        return draftId;
    }

    // The services as the app has them, with the failed uploads kept in the test's own database; the requests go through the recorder, when there is one.
    private static UploadServices CreateServices(ApiTestHost host, EventBus eventBus, FailedUploadFixture kept, RequestRecordingHandler? recorder = null)
    {
        HttpClient client = recorder is null ? host.Client : host.CreateClient(recorder);
        ModDraftClient modDraftClient = new ModDraftClient(new ApiRequestSender(new FakeHttpClientFactory(client)));
        FailedUploadService failedUploads = new FailedUploadService(kept.CreateStore(), eventBus);
        UnfinishedUploadService unfinished = new UnfinishedUploadService(modDraftClient, failedUploads, eventBus);
        TestCardImageCreator cardImageCreator = new TestCardImageCreator();
        ModUploadService upload = new ModUploadService(modDraftClient, cardImageCreator, new ProgressService(eventBus), eventBus, failedUploads, unfinished);

        return new UploadServices(upload, failedUploads, unfinished, cardImageCreator);
    }

    private static DiscoveredApi CreateApi(ApiTestHost host) =>
        new DiscoveredApi("Test Api", host.Client.BaseAddress!);

    private sealed class UploadServices
    {
        public ModUploadService Upload { get; }

        public FailedUploadService FailedUploads { get; }

        public UnfinishedUploadService Unfinished { get; }

        public TestCardImageCreator CardImageCreator { get; }

        public UploadServices(ModUploadService upload, FailedUploadService failedUploads, UnfinishedUploadService unfinished, TestCardImageCreator cardImageCreator)
        {
            Upload = upload;
            FailedUploads = failedUploads;
            Unfinished = unfinished;
            CardImageCreator = cardImageCreator;
        }
    }
}
