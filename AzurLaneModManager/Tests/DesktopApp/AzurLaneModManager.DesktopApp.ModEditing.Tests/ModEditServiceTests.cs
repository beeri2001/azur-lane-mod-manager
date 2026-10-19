using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.ApiContract.Requests;
using AzurLaneModManager.DesktopApp.ApiIntegration;
using AzurLaneModManager.Events;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Progress;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.DesktopApp.ModEditing.Tests;

public sealed class ModEditServiceTests
{
    [Fact]
    public async Task SavesTheDetailsKeepsTheFilesAndTellsTheApp()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        EventBus eventBus = new EventBus(null, exception => throw exception);
        List<ModEdited> published = [];
        using IDisposable subscription = eventBus.Subscribe<ModEdited>(published.Add);
        ModEditService service = CreateService(host, eventBus);
        Mod mod = await TestMod.Factory.Create("Old name").UploadAndCommitAsync(host);
        EditedModDetails details = new EditedModDetails(mod);
        details.Name = "New name";
        details.Tags.Add("edited");

        ModEditResult result = await service.SaveAsync(CreateApi(host), details);
        Mod catalogMod = Assert.Single(await host.GetModsAsync());

        IEnumerable<(Guid Id, string ContentHash)> uploadedFileQuery =
            from file in mod.Files
            orderby file.Id
            select (file.Id, file.ContentHash);

        IEnumerable<(Guid Id, string ContentHash)> savedFileQuery =
            from file in catalogMod.Files
            orderby file.Id
            select (file.Id, file.ContentHash);

        List<(Guid Id, string ContentHash)> uploadedFiles = uploadedFileQuery.ToList();
        List<(Guid Id, string ContentHash)> savedFiles = savedFileQuery.ToList();

        Assert.Equal(ModEditOutcome.Saved, result.Outcome);
        Assert.Equal("New name", result.EditedMod?.Name);
        Assert.Equal("New name", catalogMod.Name);
        Assert.Contains("edited", catalogMod.Tags);
        Assert.Equal(mod.Revision + 1, catalogMod.Revision);
        Assert.Equal(uploadedFiles, savedFiles);
        Assert.Equal("New name", Assert.Single(published).Mod.Name);
    }

    [Fact]
    public async Task SendsTheReplacedAndAddedFilesRemovesTheOthersAndReplacesThePreview()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        using TemporaryDirectory sources = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        EventBus eventBus = new EventBus(null, exception => throw exception);
        List<ProgressChanged> progress = [];
        using IDisposable subscription = eventBus.Subscribe<ProgressChanged>(progress.Add);
        ModEditService service = CreateService(host, eventBus);
        Mod mod = await TestMod.Factory.Create("Edited files", fileCount: 3).UploadAndCommitAsync(host);
        byte[] replacement = [1, 2, 3, 4];
        byte[] addition = [5, 6, 7];
        EditedModDetails details = new EditedModDetails(mod);
        string keptPath = details.Files[0].TargetPath!;
        string replacedPath = details.Files[1].TargetPath!;
        details.ReplaceFile(details.Files[1], WriteFile(sources, "replacement", replacement));
        details.RemoveFile(details.Files[2]);
        details.AddFile(WriteFile(sources, Path.Combine("live2d", "added_bundle"), addition));
        details.ReplacePreview(WriteFile(sources, "preview.png", TestMod.PngImage));

        ModEditResult result = await service.SaveAsync(CreateApi(host), details);
        Mod catalogMod = Assert.Single(await host.GetModsAsync());
        using HttpResponseMessage previewResponse = await host.SendAsync(new GetModPreviewRequest(mod.Id));
        byte[] preview = await previewResponse.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);

        IEnumerable<string> pathQuery =
            from file in catalogMod.Files
            orderby file.TargetPath
            select file.TargetPath;

        IEnumerable<string> expectedPathQuery =
            from path in new[] { "AssetBundles/live2d/added_bundle", keptPath, replacedPath }
            orderby path
            select path;

        List<string> paths = pathQuery.ToList();
        List<string> expectedPaths = expectedPathQuery.ToList();

        Assert.Equal(ModEditOutcome.Saved, result.Outcome);
        Assert.Equal(expectedPaths, paths);
        Assert.Equal(TestMod.HashOf(replacement), Assert.Single(catalogMod.Files, file => file.TargetPath == replacedPath).ContentHash);
        Assert.Equal(TestMod.HashOf(addition), Assert.Single(catalogMod.Files, file => file.TargetPath == "AssetBundles/live2d/added_bundle").ContentHash);
        Assert.True(catalogMod.HasPreviewImage);
        Assert.Equal(TestMod.PngImage, preview);
        ProgressSnapshot finalProgress = Assert.Single(progress, change => change.HasEnded).FinalSnapshot!;
        Assert.Equal(ModEditProgressKind.Save, finalProgress.Kind);
        Assert.Equal(3, finalProgress.DoneCount);
        Assert.Equal(3, finalProgress.TotalCount);
    }

    [Fact]
    public async Task RemovesThePreview()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ModEditService service = CreateService(host, new EventBus(null, exception => throw exception));
        Mod mod = await TestMod.Factory.Create("With a preview", preview: TestMod.PngImage).UploadAndCommitAsync(host);
        EditedModDetails details = new EditedModDetails(mod);
        details.RemovePreview();

        ModEditResult result = await service.SaveAsync(CreateApi(host), details);

        Assert.Equal(ModEditOutcome.Saved, result.Outcome);
        Assert.False(Assert.Single(await host.GetModsAsync()).HasPreviewImage);
    }

    [Fact]
    public async Task AFileThatCannotBeReadLeavesTheModAsItWasAndTheEditCanBeSavedAgain()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        using TemporaryDirectory sources = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ModEditService service = CreateService(host, new EventBus(null, exception => throw exception));
        Mod mod = await TestMod.Factory.Create("Moved file").UploadAndCommitAsync(host);
        EditedModDetails details = new EditedModDetails(mod);
        string replacementPath = Path.Combine(sources.Path, "moved away");
        details.ReplaceFile(details.Files[0], replacementPath);

        ModEditResult unreadable = await service.SaveAsync(CreateApi(host), details);
        Mod unchangedMod = Assert.Single(await host.GetModsAsync());
        await File.WriteAllBytesAsync(replacementPath, [9, 9, 9], TestContext.Current.CancellationToken);
        ModEditResult saved = await service.SaveAsync(CreateApi(host), details);

        Assert.Equal(ModEditOutcome.FileUnreadable, unreadable.Outcome);
        Assert.Equal(mod.Revision, unchangedMod.Revision);
        Assert.Equal(ModEditOutcome.Saved, saved.Outcome);
    }

    [Fact]
    public async Task ATakenNameIsRefusedAndTheModCanBeSavedAgainAfterwards()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ModEditService service = CreateService(host, new EventBus(null, exception => throw exception));
        Mod mod = await TestMod.Factory.Create("Edited mod").UploadAndCommitAsync(host);
        await TestMod.Factory.Create("Other mod").UploadAndCommitAsync(host);
        EditedModDetails details = new EditedModDetails(mod);
        details.Name = "Other mod";

        ModEditResult refused = await service.SaveAsync(CreateApi(host), details);
        details.Name = "Free name";
        ModEditResult saved = await service.SaveAsync(CreateApi(host), details);

        Assert.Equal(ModEditOutcome.Refused, refused.Outcome);
        Assert.Null(refused.EditedMod);
        Assert.Equal(ModEditOutcome.Saved, saved.Outcome);
        Assert.Contains(await host.GetModsAsync(), catalogMod => catalogMod.Name == "Free name");
    }

    [Fact]
    public async Task AModBeingEditedElsewhereIsRefused()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ModEditService service = CreateService(host, new EventBus(null, exception => throw exception));
        Mod mod = await TestMod.Factory.Create("Edited twice").UploadAndCommitAsync(host);
        ModEditClient otherClient = new ModEditClient(new ApiRequestSender(host.Client));
        await otherClient.StartAsync(CreateApi(host), mod.Id, new EditedModDetails(mod).ToEditStart(), TestContext.Current.CancellationToken);
        EditedModDetails details = new EditedModDetails(mod);
        details.Description = "Changed";

        ModEditResult result = await service.SaveAsync(CreateApi(host), details);

        Assert.Equal(ModEditOutcome.Refused, result.Outcome);
        Assert.Equal(mod.Description, Assert.Single(await host.GetModsAsync()).Description);
    }

    [Fact]
    public async Task ADeletedModIsGone()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ModEditService service = CreateService(host, new EventBus(null, exception => throw exception));
        Mod mod = await TestMod.Factory.Create("Deleted mod").UploadAndCommitAsync(host);
        EditedModDetails details = new EditedModDetails(mod);
        details.Description = "Changed";
        using HttpResponseMessage deleteResponse = await host.SendAsync(new DeleteModRequest(mod.Id));

        ModEditResult result = await service.SaveAsync(CreateApi(host), details);

        Assert.Equal(ModEditOutcome.ModGone, result.Outcome);
    }

    [Fact]
    public async Task SavesTheEditAsANewModAndLeavesTheModAsItWas()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        using TemporaryDirectory sources = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        EventBus eventBus = new EventBus(null, exception => throw exception);
        List<ModCopied> published = [];
        using IDisposable subscription = eventBus.Subscribe<ModCopied>(published.Add);
        ModEditService service = CreateService(host, eventBus);
        Mod mod = await TestMod.Factory.Create("Original", fileCount: 2).UploadAndCommitAsync(host);
        byte[] replacement = [1, 2, 3, 4];
        EditedModDetails details = new EditedModDetails(mod);
        string replacedPath = details.Files[0].TargetPath!;
        details.Name = "Copy";
        details.Description = "Changed in the copy";
        details.ReplaceFile(details.Files[0], WriteFile(sources, "replacement", replacement));

        ModEditResult result = await service.SaveAsNewAsync(CreateApi(host), details);
        IReadOnlyList<Mod> catalogMods = await host.GetModsAsync();
        Mod original = Assert.Single(catalogMods, catalogMod => catalogMod.Id == mod.Id);
        Mod copy = Assert.Single(catalogMods, catalogMod => catalogMod.Id != mod.Id);

        Assert.Equal(ModEditOutcome.Saved, result.Outcome);
        Assert.Equal(copy.Id, result.EditedMod?.Id);
        Assert.Equal("Original", original.Name);
        Assert.Equal(mod.Description, original.Description);
        Assert.Equal(mod.Revision, original.Revision);
        Assert.Equal(mod.Files[0].ContentHash, Assert.Single(original.Files, file => file.TargetPath == replacedPath).ContentHash);
        Assert.Equal("Copy", copy.Name);
        Assert.Equal("Changed in the copy", copy.Description);
        Assert.Equal(TestMod.HashOf(replacement), Assert.Single(copy.Files, file => file.TargetPath == replacedPath).ContentHash);
        Assert.Equal(2, copy.Files.Count);
        Assert.Equal(copy.Id, Assert.Single(published).Mod.Id);
    }

    [Fact]
    public async Task ANewNameAloneCopiesTheModWithoutEditingIt()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ModEditService service = CreateService(host, new EventBus(null, exception => throw exception));
        Mod mod = await TestMod.Factory.Create("Original", preview: TestMod.PngImage).UploadAndCommitAsync(host);
        EditedModDetails details = new EditedModDetails(mod);
        details.Name = "Copy";

        ModEditResult result = await service.SaveAsNewAsync(CreateApi(host), details);
        Mod copy = Assert.Single(await host.GetModsAsync(), catalogMod => catalogMod.Id != mod.Id);

        Assert.Equal(ModEditOutcome.Saved, result.Outcome);
        Assert.Equal("Copy", copy.Name);
        Assert.Equal(1, copy.Revision);
        Assert.True(copy.HasPreviewImage);
    }

    [Fact]
    public async Task SavingAsNewUnderTheModsOwnNameIsRefused()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ModEditService service = CreateService(host, new EventBus(null, exception => throw exception));
        Mod mod = await TestMod.Factory.Create("Original").UploadAndCommitAsync(host);
        EditedModDetails details = new EditedModDetails(mod);
        details.Description = "Changed";

        ModEditResult result = await service.SaveAsNewAsync(CreateApi(host), details);

        Assert.Equal(ModEditOutcome.Refused, result.Outcome);
        Assert.Null(result.EditedMod);
        Assert.Equal(mod.Description, Assert.Single(await host.GetModsAsync()).Description);
    }

    [Fact]
    public async Task ACopyWhoseEditFailsIsDeletedAgain()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        using TemporaryDirectory sources = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        EventBus eventBus = new EventBus(null, exception => throw exception);
        List<ModCopied> published = [];
        using IDisposable subscription = eventBus.Subscribe<ModCopied>(published.Add);
        ModEditService service = CreateService(host, eventBus);
        Mod mod = await TestMod.Factory.Create("Original").UploadAndCommitAsync(host);
        EditedModDetails details = new EditedModDetails(mod);
        details.Name = "Copy";
        details.ReplaceFile(details.Files[0], Path.Combine(sources.Path, "moved away"));

        ModEditResult result = await service.SaveAsNewAsync(CreateApi(host), details);

        Assert.Equal(ModEditOutcome.FileUnreadable, result.Outcome);
        Assert.Equal(mod.Id, Assert.Single(await host.GetModsAsync()).Id);
        Assert.Empty(published);
    }

    [Fact]
    public async Task DeletesTheModAndTellsTheApp()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        EventBus eventBus = new EventBus(null, exception => throw exception);
        List<ModDeleted> published = [];
        using IDisposable subscription = eventBus.Subscribe<ModDeleted>(published.Add);
        ModEditService service = CreateService(host, eventBus);
        Mod mod = await TestMod.Factory.Create("Deleted mod").UploadAndCommitAsync(host);
        Mod keptMod = await TestMod.Factory.Create("Kept mod").UploadAndCommitAsync(host);

        ModDeleteOutcome outcome = await service.DeleteAsync(CreateApi(host), mod.Id);

        Assert.Equal(ModDeleteOutcome.Deleted, outcome);
        Assert.Equal(keptMod.Id, Assert.Single(await host.GetModsAsync()).Id);
        Assert.Equal(mod.Id, Assert.Single(published).ModId);
    }

    [Fact]
    public async Task AModThatIsGoneAlreadyCountsAsDeleted()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ModEditService service = CreateService(host, new EventBus(null, exception => throw exception));

        ModDeleteOutcome outcome = await service.DeleteAsync(CreateApi(host), Guid.NewGuid());

        Assert.Equal(ModDeleteOutcome.Deleted, outcome);
    }

    private static ModEditService CreateService(ApiTestHost host, EventBus eventBus) =>
        new ModEditService(new ModEditClient(new ApiRequestSender(host.Client)), new ProgressService(eventBus), eventBus);

    // The in-process Api, as the discovery would have found it.
    private static DiscoveredApi CreateApi(ApiTestHost host) =>
        new DiscoveredApi("Test Api", host.Client.BaseAddress!);

    // A file on "this PC", in a directory of the test's own.
    private static string WriteFile(TemporaryDirectory directory, string relativePath, byte[] content)
    {
        string filePath = Path.Combine(directory.Path, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        File.WriteAllBytes(filePath, content);

        return filePath;
    }
}
