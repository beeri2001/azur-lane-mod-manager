using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Edits;
using AzurLaneModManager.Mods.Previews;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Tests;

public sealed class ModEditClientTests
{
    [Fact]
    public async Task EditsTheDetailsAFileThePreviewAndTheCardImageAndCommitsIt()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ModEditClient client = new ModEditClient(new ApiRequestSender(new FakeHttpClientFactory(host.Client)));
        DiscoveredApi api = CreateApi(host);
        TestMod testMod = TestMod.Factory.Create("Old name");
        Mod mod = await testMod.UploadAndCommitAsync(host);
        string keptPath = mod.Files[0].TargetPath;
        string replacedPath = mod.Files[1].TargetPath;
        byte[] newContent = [1, 2, 3, 4];
        ModEditStart start = CreateStartKeepingEverything(mod);
        start.Name = "New name";
        start.KeptFilePaths = [keptPath];
        start.UploadedFilePaths = [replacedPath];
        start.PreviewChange = ModPreviewChange.Replace;
        start.CardImageChange = ModPreviewChange.Replace;
        start.PreviewPlacement = new ModPreviewPlacement { CardCenterX = 0.3, CardZoom = 2 };
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        await client.StartAsync(api, mod.Id, start, cancellationToken);
        ModEditFile uploadedFile = await client.UploadFileAsync(api, mod.Id, replacedPath, new MemoryStream(newContent), cancellationToken);
        await client.UploadPreviewAsync(api, mod.Id, new MemoryStream(TestMod.PngImage), cancellationToken);
        await client.UploadCardImageAsync(api, mod.Id, new MemoryStream(TestMod.JpegImage), cancellationToken);
        Mod editedMod = await client.CommitAsync(api, mod.Id, [], cancellationToken);
        Mod catalogMod = Assert.Single(await host.GetModsAsync());

        Assert.Equal(TestMod.HashOf(newContent), uploadedFile.ContentHash);
        Assert.Equal(mod.Id, editedMod.Id);
        Assert.Equal(mod.Revision + 1, editedMod.Revision);
        Assert.Equal("New name", catalogMod.Name);
        Assert.True(catalogMod.HasPreviewImage);
        Assert.True(catalogMod.HasCardImage);
        Assert.Equal(0.3, catalogMod.PreviewPlacement.CardCenterX);
        Assert.Equal(2, catalogMod.PreviewPlacement.CardZoom);
        Assert.Equal(TestMod.HashOf(newContent), catalogMod.Files.Single(file => file.TargetPath == replacedPath).ContentHash);
        Assert.Equal(mod.Files[0].ContentHash, catalogMod.Files.Single(file => file.TargetPath == keptPath).ContentHash);
    }

    [Fact]
    public async Task CancellingLeavesTheModAsItWas()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ModEditClient client = new ModEditClient(new ApiRequestSender(new FakeHttpClientFactory(host.Client)));
        DiscoveredApi api = CreateApi(host);
        Mod mod = await TestMod.Factory.Create("Kept name").UploadAndCommitAsync(host);
        ModEditStart start = CreateStartKeepingEverything(mod);
        start.Name = "Never saved";
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await client.StartAsync(api, mod.Id, start, cancellationToken);

        await client.CancelAsync(api, mod.Id, cancellationToken);
        Mod catalogMod = Assert.Single(await host.GetModsAsync());
        ModServerRefusedException exception = await Assert.ThrowsAsync<ModServerRefusedException>(
            () => client.CancelAsync(api, mod.Id, cancellationToken));

        Assert.Equal("Kept name", catalogMod.Name);
        Assert.Equal(mod.Revision, catalogMod.Revision);
        Assert.Equal(ModServerRefusal.NotFound, exception.Refusal);
    }

    [Fact]
    public async Task ReportsASecondEditOfTheModAsAConflictWhenStarting()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ModEditClient client = new ModEditClient(new ApiRequestSender(new FakeHttpClientFactory(host.Client)));
        DiscoveredApi api = CreateApi(host);
        Mod mod = await TestMod.Factory.Create("Edited twice").UploadAndCommitAsync(host);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await client.StartAsync(api, mod.Id, CreateStartKeepingEverything(mod), cancellationToken);

        ModServerRefusedException exception = await Assert.ThrowsAsync<ModServerRefusedException>(
            () => client.StartAsync(api, mod.Id, CreateStartKeepingEverything(mod), cancellationToken));

        Assert.Equal(ModServerRefusal.Conflict, exception.Refusal);
    }

    [Fact]
    public async Task ReportsAnUnknownModAsNotFoundWhenStarting()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ModEditClient client = new ModEditClient(new ApiRequestSender(new FakeHttpClientFactory(host.Client)));
        Mod mod = await TestMod.Factory.Create("Some mod").UploadAndCommitAsync(host);

        ModServerRefusedException exception = await Assert.ThrowsAsync<ModServerRefusedException>(
            () => client.StartAsync(CreateApi(host), Guid.NewGuid(), CreateStartKeepingEverything(mod), TestContext.Current.CancellationToken));

        Assert.Equal(ModServerRefusal.NotFound, exception.Refusal);
    }

    [Fact]
    public async Task ReportsAnIncompleteEditAsAConflictWhenCommitting()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ModEditClient client = new ModEditClient(new ApiRequestSender(new FakeHttpClientFactory(host.Client)));
        DiscoveredApi api = CreateApi(host);
        Mod mod = await TestMod.Factory.Create("Incomplete edit").UploadAndCommitAsync(host);
        ModEditStart start = CreateStartKeepingEverything(mod);
        start.PreviewChange = ModPreviewChange.Replace;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await client.StartAsync(api, mod.Id, start, cancellationToken);

        ModServerRefusedException exception = await Assert.ThrowsAsync<ModServerRefusedException>(
            () => client.CommitAsync(api, mod.Id, [], cancellationToken));

        Assert.Equal(ModServerRefusal.Conflict, exception.Refusal);
    }

    // An edit that changes nothing: every file kept, the preview too.
    private static ModEditStart CreateStartKeepingEverything(Mod mod) =>
        new ModEditStart
        {
            Name = mod.Name,
            Description = mod.Description,
            Authors = mod.Authors.ToList(),
            Source = mod.Source,
            Category = mod.Category,
            SubCategory = mod.SubCategory,
            ShipOrCharacterIds = mod.ShipOrCharacterIds.ToList(),
            KeptFilePaths = mod.Files.Select(file => file.TargetPath).ToList()
        };

    // The in-process Api, as the discovery would have found it.
    private static DiscoveredApi CreateApi(ApiTestHost host) =>
        new DiscoveredApi("Test Api", host.Client.BaseAddress!);
}
