using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Uploading;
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
        EventBus eventBus = new EventBus(null, exception => throw exception);
        List<ModsUploaded> published = [];
        using IDisposable subscription = eventBus.Subscribe<ModsUploaded>(published.Add);
        ModUploadService service = CreateService(host, eventBus);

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
        await TestMod.Factory.Create("Atago - Bunny").UploadAndCommitAsync(host);
        ModUploadService service = CreateService(host, new EventBus(null, exception => throw exception));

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
        ModUploadService service = CreateService(host, new EventBus(null, exception => throw exception));
        IReadOnlyList<ReviewedMod> reviewedMods = PlanMods(mods.Path);
        File.Delete(bundlePath);

        IReadOnlyList<ModUploadResult> results = await service.UploadAsync(CreateApi(host), reviewedMods);

        Assert.Equal(ModUploadOutcome.FileUnreadable, Assert.Single(results).Outcome);
        Assert.Empty(await host.GetModsAsync());
        Assert.Empty(await host.GetDraftsAsync());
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

    private static ModUploadService CreateService(ApiTestHost host, EventBus eventBus) =>
        new ModUploadService(new ModDraftClient(host.Client), new ProgressService(eventBus), eventBus);

    private static DiscoveredApi CreateApi(ApiTestHost host) =>
        new DiscoveredApi("Test Api", host.Client.BaseAddress!);
}
