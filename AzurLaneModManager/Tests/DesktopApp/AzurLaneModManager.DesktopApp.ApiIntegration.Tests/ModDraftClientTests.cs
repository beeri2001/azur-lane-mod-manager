using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Tests;

public sealed class ModDraftClientTests
{
    [Fact]
    public async Task UploadsAModWithItsPreviewAndCardImageAndCommitsIt()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ModDraftClient client = new ModDraftClient(new ApiRequestSender(new FakeHttpClientFactory(host.Client)));
        DiscoveredApi api = CreateApi(host);
        TestMod testMod = TestMod.Factory.Create("Uploaded mod", preview: TestMod.PngImage, cardImage: TestMod.JpegImage);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        Guid modId = Guid.NewGuid();

        await client.StartAsync(api, modId, testMod.Start, cancellationToken);
        List<ModDraftFile> uploadedFiles = [];
        foreach ((string targetPath, byte[] content) in testMod.Files)
            uploadedFiles.Add(await client.UploadFileAsync(api, modId, targetPath, new MemoryStream(content), cancellationToken));

        await client.UploadPreviewAsync(api, modId, new MemoryStream(testMod.Preview!), cancellationToken);
        await client.UploadCardImageAsync(api, modId, new MemoryStream(testMod.CardImage!), cancellationToken);
        Mod committedMod = await client.CommitAsync(api, modId, cancellationToken);
        List<Mod> catalog = await host.GetModsAsync();

        Assert.Equal(testMod.Files.Values.Select(TestMod.HashOf), uploadedFiles.Select(file => file.ContentHash));
        Assert.Equal(modId, committedMod.Id);
        Mod catalogMod = Assert.Single(catalog);
        Assert.Equal("Uploaded mod", catalogMod.Name);
        Assert.True(catalogMod.HasPreviewImage);
        Assert.True(catalogMod.HasCardImage);
        Assert.Equal(testMod.Files.Keys.Order(), catalogMod.Files.Select(file => file.TargetPath).Order());
    }

    [Fact]
    public async Task ReportsATakenNameAsAConflictWhenStarting()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ModDraftClient client = new ModDraftClient(new ApiRequestSender(new FakeHttpClientFactory(host.Client)));
        TestMod testMod = TestMod.Factory.Create("Taken name");
        await testMod.UploadAndCommitAsync(host);

        ModServerRefusedException exception = await Assert.ThrowsAsync<ModServerRefusedException>(
            () => client.StartAsync(CreateApi(host), Guid.NewGuid(), testMod.Start, TestContext.Current.CancellationToken));

        Assert.Equal(ModServerRefusal.Conflict, exception.Refusal);
    }

    [Fact]
    public async Task ReportsAModWithoutFilesAsInvalidWhenStarting()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ModDraftClient client = new ModDraftClient(new ApiRequestSender(new FakeHttpClientFactory(host.Client)));
        ModDraftStart start = new ModDraftStart { Name = "No files", Category = "skin" };

        ModServerRefusedException exception = await Assert.ThrowsAsync<ModServerRefusedException>(
            () => client.StartAsync(CreateApi(host), Guid.NewGuid(), start, TestContext.Current.CancellationToken));

        Assert.Equal(ModServerRefusal.Invalid, exception.Refusal);
    }

    [Fact]
    public async Task ReportsAnIncompleteDraftAsAConflictWhenCommitting()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ModDraftClient client = new ModDraftClient(new ApiRequestSender(new FakeHttpClientFactory(host.Client)));
        DiscoveredApi api = CreateApi(host);
        TestMod testMod = TestMod.Factory.Create("Incomplete mod");
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid modId = Guid.NewGuid();
        await client.StartAsync(api, modId, testMod.Start, cancellationToken);

        ModServerRefusedException exception = await Assert.ThrowsAsync<ModServerRefusedException>(
            () => client.CommitAsync(api, modId, cancellationToken));

        Assert.Equal(ModServerRefusal.Conflict, exception.Refusal);
    }

    [Fact]
    public async Task ListsAnUnfinishedDraftUntilItIsCancelled()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ModDraftClient client = new ModDraftClient(new ApiRequestSender(new FakeHttpClientFactory(host.Client)));
        DiscoveredApi api = CreateApi(host);
        TestMod testMod = TestMod.Factory.Create("Cancelled mod");
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid modId = Guid.NewGuid();
        await client.StartAsync(api, modId, testMod.Start, cancellationToken);

        IReadOnlyList<ModDraft> draftsBefore = await client.GetDraftsAsync(api, cancellationToken);
        await client.CancelAsync(api, modId, cancellationToken);
        IReadOnlyList<ModDraft> draftsAfter = await client.GetDraftsAsync(api, cancellationToken);

        Assert.Equal(modId, Assert.Single(draftsBefore).Id);
        Assert.Empty(draftsAfter);
    }

    [Fact]
    public async Task ChangesADraftsDetailsAndReportsAnUnknownOneAsNotFound()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ModDraftClient client = new ModDraftClient(new ApiRequestSender(new FakeHttpClientFactory(host.Client)));
        DiscoveredApi api = CreateApi(host);
        TestMod testMod = TestMod.Factory.Create("Changed mod");
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid modId = Guid.NewGuid();
        await client.StartAsync(api, modId, testMod.Start, cancellationToken);
        testMod.Start.Name = "Changed mod, renamed";

        await client.UpdateAsync(api, modId, testMod.Start, cancellationToken);
        ModServerRefusedException exception = await Assert.ThrowsAsync<ModServerRefusedException>(
            () => client.UpdateAsync(api, Guid.NewGuid(), testMod.Start, cancellationToken));

        Assert.Equal("Changed mod, renamed", Assert.Single(await client.GetDraftsAsync(api, cancellationToken)).Name);
        Assert.Equal(ModServerRefusal.NotFound, exception.Refusal);
    }

    [Fact]
    public async Task ReportsAnUnknownDraftAsNotFound()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ModDraftClient client = new ModDraftClient(new ApiRequestSender(new FakeHttpClientFactory(host.Client)));

        ModServerRefusedException exception = await Assert.ThrowsAsync<ModServerRefusedException>(
            () => client.CancelAsync(CreateApi(host), Guid.NewGuid(), TestContext.Current.CancellationToken));

        Assert.Equal(ModServerRefusal.NotFound, exception.Refusal);
    }

    // The in-process Api, as the discovery would have found it.
    private static DiscoveredApi CreateApi(ApiTestHost host) =>
        new DiscoveredApi("Test Api", host.Client.BaseAddress!);
}
