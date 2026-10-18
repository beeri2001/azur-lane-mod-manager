using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Uploading;
using AzurLaneModManager.DesktopApp.Uploads;
using AzurLaneModManager.Events;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Reviewing;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Progress;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Tests;

public sealed class ModUploadServiceTests
{
    [Fact]
    public async Task UploadsReviewedModsWithTheirFilesAndPreviewAndSaysSo()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        using TemporaryDirectory data = new TemporaryDirectory();
        WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4", withPreview: true);
        WriteMod(mods.Path, "Atago - Bunny", "aidang_4", withPreview: false);
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        using KeptFailedUploads kept = new KeptFailedUploads(data.Path);
        EventBus eventBus = new EventBus(null, exception => throw exception);
        List<ModsUploaded> published = [];
        using IDisposable subscription = eventBus.Subscribe<ModsUploaded>(published.Add);
        ModUploadService service = CreateService(host, eventBus, kept);

        IReadOnlyList<ModUploadResult> results = await service.UploadAsync(CreateApi(host), PlanMods(mods.Path));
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
        Assert.Equal(["AssetBundles/painting/gaoxiong_4"], takao.Files.Select(file => file.TargetPath));
        Assert.Same(results, Assert.Single(published).Results);
    }

    [Fact]
    public async Task ReportsATakenNameAndStillUploadsTheOtherMods()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        using TemporaryDirectory data = new TemporaryDirectory();
        WriteMod(mods.Path, "Atago - Bunny", "aidang_4", withPreview: false);
        WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4", withPreview: false);
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        using KeptFailedUploads kept = new KeptFailedUploads(data.Path);
        await TestMod.Factory.Create("Atago - Bunny").UploadAndCommitAsync(host);
        ModUploadService service = CreateService(host, new EventBus(null, exception => throw exception), kept);

        IReadOnlyList<ModUploadResult> results = await service.UploadAsync(CreateApi(host), PlanMods(mods.Path));

        Assert.Equal([ModUploadOutcome.NameTaken, ModUploadOutcome.Uploaded], results.Select(result => result.Outcome));
        Assert.Equal(2, (await host.GetModsAsync()).Count);
    }

    [Fact]
    public async Task AFileThatIsGoneLeavesNoDraftBehind()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        using TemporaryDirectory data = new TemporaryDirectory();
        string bundlePath = WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4", withPreview: false);
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        using KeptFailedUploads kept = new KeptFailedUploads(data.Path);
        ModUploadService service = CreateService(host, new EventBus(null, exception => throw exception), kept);
        IReadOnlyList<ReviewedMod> reviewedMods = PlanMods(mods.Path);
        File.Delete(bundlePath);

        IReadOnlyList<ModUploadResult> results = await service.UploadAsync(CreateApi(host), reviewedMods);

        Assert.Equal(ModUploadOutcome.FileUnreadable, Assert.Single(results).Outcome);
        Assert.Empty(await host.GetModsAsync());
        Assert.Empty(await host.GetDraftsAsync());
    }

    [Fact]
    public async Task KeepsAFailedModWithItsEditsAfterARestart()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        using TemporaryDirectory data = new TemporaryDirectory();
        using TemporaryDirectory keptDirectory = new TemporaryDirectory();
        string bundlePath = WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4", withPreview: true);
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        using KeptFailedUploads kept = new KeptFailedUploads(keptDirectory.Path);
        ModUploadService service = CreateService(host, new EventBus(null, exception => throw exception), kept);
        ReviewedMod reviewedMod = Assert.Single(PlanMods(mods.Path));
        reviewedMod.Draft.Name = "Takao - Renamed";
        reviewedMod.Draft.CharacterOrShip = "Takao";
        File.Delete(bundlePath);

        await service.UploadAsync(CreateApi(host), [reviewedMod]);
        FailedUpload failedUpload = Assert.Single(await kept.CreateStore().GetFailedUploadsAsync(TestContext.Current.CancellationToken));
        ReviewedMod restored = failedUpload.Restore();

        Assert.Equal(ModUploadOutcome.FileUnreadable, failedUpload.Outcome);
        Assert.Null(failedUpload.LeftDraftId);
        Assert.Equal("Takao - Renamed", restored.Draft.Name);
        Assert.Equal("Takao", restored.Draft.CharacterOrShip);
        Assert.Equal(reviewedMod.Draft.FilePaths, restored.Draft.FilePaths);
        Assert.Equal(reviewedMod.ProposedMod.PreviewImagePath, restored.ProposedMod.PreviewImagePath);
        Assert.Equal([bundlePath], restored.Files.Select(file => file.SourcePath));
    }

    [Fact]
    public async Task AModCheckedAgainIsUploadedAndNoLongerKept()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        using TemporaryDirectory data = new TemporaryDirectory();
        using TemporaryDirectory keptDirectory = new TemporaryDirectory();
        string bundlePath = WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4", withPreview: false);
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        using KeptFailedUploads kept = new KeptFailedUploads(keptDirectory.Path);
        EventBus eventBus = new EventBus(null, exception => throw exception);
        FailedUploadService failedUploadService = CreateFailedUploadService(host, eventBus, kept);
        ModUploadService service = CreateService(host, eventBus, failedUploadService);
        ReviewedMod reviewedMod = Assert.Single(PlanMods(mods.Path));
        reviewedMod.Draft.Name = "Takao - Renamed";
        File.Delete(bundlePath);
        await service.UploadAsync(CreateApi(host), [reviewedMod]);
        File.WriteAllBytes(bundlePath, [1, 2, 3, 4]);

        IReadOnlyList<ReviewedMod> checkedAgain = await failedUploadService.CheckAgainAsync(CreateApi(host));
        IReadOnlyList<ModUploadResult> results = await service.UploadAsync(CreateApi(host), checkedAgain);

        Assert.Equal(ModUploadOutcome.Uploaded, Assert.Single(results).Outcome);
        Assert.Equal("Takao - Renamed", Assert.Single(await host.GetModsAsync()).Name);
        Assert.Empty(await failedUploadService.GetFailedUploadsAsync());
    }

    [Fact]
    public async Task AModThatFailsAgainTakesThePlaceOfItsFailedUploadWithItsNewEdits()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        using TemporaryDirectory data = new TemporaryDirectory();
        using TemporaryDirectory keptDirectory = new TemporaryDirectory();
        string bundlePath = WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4", withPreview: false);
        string textureBundlePath = Path.Combine(Path.GetDirectoryName(bundlePath)!, "gaoxiong_4_tex");
        File.WriteAllBytes(textureBundlePath, [5, 6, 7, 8]);
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        using KeptFailedUploads kept = new KeptFailedUploads(keptDirectory.Path);
        EventBus eventBus = new EventBus(null, exception => throw exception);
        FailedUploadService failedUploadService = CreateFailedUploadService(host, eventBus, kept);
        ModUploadService service = CreateService(host, eventBus, failedUploadService);
        ReviewedMod reviewedMod = Assert.Single(PlanMods(mods.Path));
        File.Delete(bundlePath);
        await service.UploadAsync(CreateApi(host), [reviewedMod]);
        FailedUpload firstFailure = Assert.Single(await failedUploadService.GetFailedUploadsAsync());

        ReviewedMod checkedAgain = Assert.Single(await failedUploadService.CheckAgainAsync(CreateApi(host)));
        checkedAgain.Draft.Name = "Takao - Renamed";
        await service.UploadAsync(CreateApi(host), [checkedAgain]);
        FailedUpload secondFailure = Assert.Single(await kept.CreateStore().GetFailedUploadsAsync(TestContext.Current.CancellationToken));

        Assert.Equal(firstFailure.Id, secondFailure.Id);
        Assert.Equal("Takao - Renamed", secondFailure.ProposedMod.ModDraft.Name);
        Assert.Equal([bundlePath, textureBundlePath], secondFailure.ProposedMod.Files.Select(file => file.SourcePath));
    }

    [Fact]
    public async Task AModBeingUploadedAgainIsNeitherListedNorCheckedAgainUntilTheUploadEnds()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        using TemporaryDirectory data = new TemporaryDirectory();
        using TemporaryDirectory keptDirectory = new TemporaryDirectory();
        WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4", withPreview: false);
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        using KeptFailedUploads kept = new KeptFailedUploads(keptDirectory.Path);
        FailedUploadService failedUploadService = CreateFailedUploadService(host, new EventBus(null, exception => throw exception), kept);
        ReviewedMod reviewedMod = Assert.Single(PlanMods(mods.Path));
        await kept.CreateStore().SaveAsync([new FailedUpload(Guid.NewGuid(), reviewedMod.ProposedMod, false, null, ModUploadOutcome.Failed, null, DateTime.UtcNow)], [], TestContext.Current.CancellationToken);
        IReadOnlyList<ReviewedMod> checkedAgain = await failedUploadService.CheckAgainAsync(CreateApi(host));

        await failedUploadService.UploadingAsync(CreateApi(host), checkedAgain);
        IReadOnlyList<FailedUpload> listedWhileUploading = await failedUploadService.GetFailedUploadsAsync();
        IReadOnlyList<ReviewedMod> checkedWhileUploading = await failedUploadService.CheckAgainAsync(CreateApi(host));
        await failedUploadService.KeepAsync(checkedAgain, []);

        Assert.Empty(listedWhileUploading);
        Assert.Empty(checkedWhileUploading);
        Assert.Single(await failedUploadService.GetFailedUploadsAsync());
    }

    [Fact]
    public async Task CheckingAgainDropsTheDraftAFailedUploadLeft()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        using TemporaryDirectory data = new TemporaryDirectory();
        using TemporaryDirectory keptDirectory = new TemporaryDirectory();
        WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4", withPreview: false);
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        using KeptFailedUploads kept = new KeptFailedUploads(keptDirectory.Path);
        FailedUploadService failedUploadService = CreateFailedUploadService(host, new EventBus(null, exception => throw exception), kept);
        ReviewedMod reviewedMod = Assert.Single(PlanMods(mods.Path));
        Guid leftDraftId = await new ModDraftClient(host.Client).StartAsync(CreateApi(host), reviewedMod.Draft, TestContext.Current.CancellationToken);
        await kept.CreateStore().SaveAsync([new FailedUpload(Guid.NewGuid(), reviewedMod.ProposedMod, false, null, ModUploadOutcome.Failed, leftDraftId, DateTime.UtcNow)], [], TestContext.Current.CancellationToken);

        IReadOnlyList<ReviewedMod> checkedAgain = await failedUploadService.CheckAgainAsync(CreateApi(host));

        Assert.Equal("Takao - Bunny", Assert.Single(checkedAgain).Draft.Name);
        Assert.Empty(await host.GetDraftsAsync());
        Assert.Null(Assert.Single(await failedUploadService.GetFailedUploadsAsync()).LeftDraftId);
    }

    [Fact]
    public async Task AModCheckedAgainWithoutTheModServerIsUploadedOnceItsLeftDraftIsDropped()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        using TemporaryDirectory data = new TemporaryDirectory();
        using TemporaryDirectory keptDirectory = new TemporaryDirectory();
        WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4", withPreview: false);
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        using KeptFailedUploads kept = new KeptFailedUploads(keptDirectory.Path);
        EventBus eventBus = new EventBus(null, exception => throw exception);
        FailedUploadService failedUploadService = CreateFailedUploadService(host, eventBus, kept);
        ModUploadService service = CreateService(host, eventBus, failedUploadService);
        ReviewedMod reviewedMod = Assert.Single(PlanMods(mods.Path));
        Guid leftDraftId = await new ModDraftClient(host.Client).StartAsync(CreateApi(host), reviewedMod.Draft, TestContext.Current.CancellationToken);
        await kept.CreateStore().SaveAsync([new FailedUpload(Guid.NewGuid(), reviewedMod.ProposedMod, false, null, ModUploadOutcome.Failed, leftDraftId, DateTime.UtcNow)], [], TestContext.Current.CancellationToken);

        IReadOnlyList<ReviewedMod> checkedAgain = await failedUploadService.CheckAgainAsync(null);
        IReadOnlyList<ModUploadResult> results = await service.UploadAsync(CreateApi(host), checkedAgain);

        Assert.Equal(ModUploadOutcome.Uploaded, Assert.Single(results).Outcome);
        Assert.Empty(await host.GetDraftsAsync());
        Assert.Empty(await failedUploadService.GetFailedUploadsAsync());
    }

    [Fact]
    public async Task ForgettingAFailedUploadKeepsTheOthersWithTheirFiles()
    {
        using TemporaryDirectory mods = new TemporaryDirectory();
        using TemporaryDirectory data = new TemporaryDirectory();
        using TemporaryDirectory keptDirectory = new TemporaryDirectory();
        WriteMod(mods.Path, "Atago - Bunny", "aidang_4", withPreview: false);
        string takaoBundlePath = WriteMod(mods.Path, "Takao - Bunny", "gaoxiong_4", withPreview: false);
        await using ApiTestHost host = await ApiTestHost.StartAsync(data.Path);
        using KeptFailedUploads kept = new KeptFailedUploads(keptDirectory.Path);
        FailedUploadService failedUploadService = CreateFailedUploadService(host, new EventBus(null, exception => throw exception), kept);
        IReadOnlyList<ReviewedMod> reviewedMods = PlanMods(mods.Path);

        IEnumerable<FailedUpload> failedUploadQuery =
            from reviewedMod in reviewedMods
            select new FailedUpload(Guid.NewGuid(), reviewedMod.ProposedMod, false, null, ModUploadOutcome.Failed, null, DateTime.UtcNow);

        List<FailedUpload> failedUploads = failedUploadQuery.ToList();
        FailedUpload atago = failedUploads.Single(failedUpload => failedUpload.ProposedMod.ModDraft.Name == "Atago - Bunny");

        await kept.CreateStore().SaveAsync(failedUploads, [], TestContext.Current.CancellationToken);
        await failedUploadService.ForgetAsync(atago.Id);
        FailedUpload left = Assert.Single(await kept.CreateStore().GetFailedUploadsAsync(TestContext.Current.CancellationToken));

        Assert.Equal("Takao - Bunny", left.ProposedMod.ModDraft.Name);
        Assert.Equal([takaoBundlePath], left.ProposedMod.Files.Select(file => file.SourcePath));
        Assert.Equal(["AssetBundles/painting/gaoxiong_4"], left.ProposedMod.Files.Select(file => file.TargetPath));
    }

    // A mod directory with one painting bundle and, if asked, a preview image. Returns the bundle's path.
    private static string WriteMod(string root, string name, string bundleName, bool withPreview)
    {
        string paintingDirectory = Path.Combine(root, name, "painting");
        Directory.CreateDirectory(paintingDirectory);
        string bundlePath = Path.Combine(paintingDirectory, bundleName);
        File.WriteAllBytes(bundlePath, [1, 2, 3, 4]);

        if (withPreview)
            File.WriteAllBytes(Path.Combine(root, name, "preview.png"), TestMod.PngImage);

        return bundlePath;
    }

    private static IReadOnlyList<ReviewedMod> PlanMods(string root)
    {
        ImportPlan plan = new ImportPlanner().Plan(root, TestContext.Current.CancellationToken);

        IEnumerable<ReviewedMod> query =
            from proposedMod in plan.Mods
            select new ReviewedMod(proposedMod);

        return query.ToList();
    }

    // The failed uploads are kept in the test's own database.
    private static ModUploadService CreateService(ApiTestHost host, EventBus eventBus, KeptFailedUploads kept) =>
        CreateService(host, eventBus, CreateFailedUploadService(host, eventBus, kept));

    private static ModUploadService CreateService(ApiTestHost host, EventBus eventBus, FailedUploadService failedUploadService) =>
        new ModUploadService(new ModDraftClient(host.Client), new ProgressService(eventBus), eventBus, failedUploadService);

    private static FailedUploadService CreateFailedUploadService(ApiTestHost host, EventBus eventBus, KeptFailedUploads kept) =>
        new FailedUploadService(kept.CreateStore(), new ModDraftClient(host.Client), eventBus);

    private static DiscoveredApi CreateApi(ApiTestHost host) =>
        new DiscoveredApi("Test Api", host.Client.BaseAddress!);
}
