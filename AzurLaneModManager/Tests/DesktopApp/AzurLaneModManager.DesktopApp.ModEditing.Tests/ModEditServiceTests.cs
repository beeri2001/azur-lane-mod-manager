using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.ApiContract.Requests;
using AzurLaneModManager.DesktopApp.ApiIntegration;
using AzurLaneModManager.Events;
using AzurLaneModManager.Mods;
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

        ModEditResult result = await service.SaveDetailsAsync(CreateApi(host), details);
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
    public async Task ATakenNameIsRefusedAndTheModCanBeSavedAgainAfterwards()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ModEditService service = CreateService(host, new EventBus(null, exception => throw exception));
        Mod mod = await TestMod.Factory.Create("Edited mod").UploadAndCommitAsync(host);
        await TestMod.Factory.Create("Other mod").UploadAndCommitAsync(host);
        EditedModDetails details = new EditedModDetails(mod);
        details.Name = "Other mod";

        ModEditResult refused = await service.SaveDetailsAsync(CreateApi(host), details);
        details.Name = "Free name";
        ModEditResult saved = await service.SaveDetailsAsync(CreateApi(host), details);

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

        ModEditResult result = await service.SaveDetailsAsync(CreateApi(host), details);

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

        ModEditResult result = await service.SaveDetailsAsync(CreateApi(host), details);

        Assert.Equal(ModEditOutcome.ModGone, result.Outcome);
    }

    private static ModEditService CreateService(ApiTestHost host, EventBus eventBus) =>
        new ModEditService(new ModEditClient(new ApiRequestSender(host.Client)), eventBus);

    // The in-process Api, as the discovery would have found it.
    private static DiscoveredApi CreateApi(ApiTestHost host) =>
        new DiscoveredApi("Test Api", host.Client.BaseAddress!);
}
