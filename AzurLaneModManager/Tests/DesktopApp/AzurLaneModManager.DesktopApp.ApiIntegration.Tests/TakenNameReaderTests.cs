using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Tests;

public sealed class TakenNameReaderTests
{
    [Fact]
    public async Task ReadsTheNamesOfEveryModAndDraftButTheEditedMod()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod editedMod = await TestMod.Factory.Create("Edited mod").UploadAndCommitAsync(host);
        await TestMod.Factory.Create("Other mod").UploadAndCommitAsync(host);
        await TestMod.Factory.Create("Unfinished upload").StartDraftAsync(host);

        IReadOnlyList<string> takenNames = await CreateReader(host).ReadForModAsync(CreateApi(host), editedMod.Id, TestContext.Current.CancellationToken);

        Assert.Equal(["Other mod", "Unfinished upload"], takenNames.Order());
    }

    [Fact]
    public async Task ReadsTheNamesOfEveryModAndDraftButTheNewModsOwnDrafts()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        await TestMod.Factory.Create("Library mod").UploadAndCommitAsync(host);
        await TestMod.Factory.Create("Other upload").StartDraftAsync(host);
        Guid ownDraftId = await TestMod.Factory.Create("Failed upload").StartDraftAsync(host);

        HashSet<Guid> ownDraftIds = [ownDraftId];

        IReadOnlyList<string> takenNames = await CreateReader(host).ReadForNewModsAsync(CreateApi(host), ownDraftIds, TestContext.Current.CancellationToken);

        Assert.Equal(["Library mod", "Other upload"], takenNames.Order());
    }

    [Fact]
    public async Task ReadsNoNamesFromAnEmptyModServer()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);

        IReadOnlyList<string> takenNames = await CreateReader(host).ReadForNewModsAsync(CreateApi(host), new HashSet<Guid>(), TestContext.Current.CancellationToken);

        Assert.Empty(takenNames);
    }

    private static TakenNameReader CreateReader(ApiTestHost host) =>
        new TakenNameReader(new ModCatalogClient(new FakeHttpClientFactory(host.Client)), new ModDraftClient(new ApiRequestSender(new FakeHttpClientFactory(host.Client))));

    private static DiscoveredApi CreateApi(ApiTestHost host) =>
        new DiscoveredApi("Test Api", host.Client.BaseAddress!);
}
