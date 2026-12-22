using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests.ModGroups;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.Events;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Edits;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.ModGroups.Tests;

/// <summary>
/// The app's side of the mod groups, against the real Api.
/// The mods of <see cref="TestMod"/> share no game files unless they get the same path.
/// </summary>
public sealed class ModGroupServiceTests
{
    [Fact]
    public async Task ReadsTheFavouritesFromTheApiAndTellsTheApp()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        FakeApiDiscovery discovery = CreateDiscovery(host);
        EventBus eventBus = new EventBus(null, exception => throw exception);
        List<ModGroupsChanged> published = [];
        using IDisposable subscription = eventBus.Subscribe<ModGroupsChanged>(published.Add);
        ModGroupService service = CreateService(host, discovery, eventBus);
        Mod favourite = await TestMod.Factory.Create("Favourite").UploadAndCommitAsync(host);
        Mod otherMod = await TestMod.Factory.Create("Other mod").UploadAndCommitAsync(host);
        Guid favouritesId = Assert.Single(await host.GetModGroupsAsync()).Id;
        using HttpResponseMessage response = await host.SendAsync(new AddModsToGroupRequest(favouritesId, [favourite.Id]));

        bool hadFavourites = service.Favourites is not null;
        await service.RefreshAsync(discovery.Api!, TestContext.Current.CancellationToken);

        Assert.False(hadFavourites);
        Assert.Equal(favouritesId, service.Favourites?.Id);
        Assert.True(service.IsFavourite(favourite.Id));
        Assert.False(service.IsFavourite(otherMod.Id));
        Assert.Single(published);
    }

    [Fact]
    public async Task AddsAndRemovesSeveralMods()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ModGroupService service = await StartServiceAsync(host);
        Mod first = await TestMod.Factory.Create("First").UploadAndCommitAsync(host);
        Mod second = await TestMod.Factory.Create("Second").UploadAndCommitAsync(host);
        Guid favouritesId = service.Favourites!.Id;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        ModGroupChangeResult addResult = await service.AddModsAsync(favouritesId, [first.Id, second.Id], [], cancellationToken);
        bool areFavourites = service.IsFavourite(first.Id) && service.IsFavourite(second.Id);
        ModGroupChangeResult removeResult = await service.RemoveModsAsync(favouritesId, [first.Id, second.Id], cancellationToken);

        Assert.Equal(ModGroupChangeOutcome.Done, addResult.Outcome);
        Assert.True(areFavourites);
        Assert.Equal(ModGroupChangeOutcome.Done, removeResult.Outcome);
        Assert.Empty(service.Favourites!.Members);
        Assert.Empty(Assert.Single(await host.GetModGroupsAsync()).Members);
    }

    [Fact]
    public async Task NamesTheFavouriteInTheWayAndReplacesItOnceAgreed()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ModGroupService service = await StartServiceAsync(host);
        Mod favourite = await TestMod.Factory.Create("Favourite").UploadAndCommitAsync(host);
        Mod newMod = await UploadCopyAsync(host, favourite, "Other version");
        Guid favouritesId = service.Favourites!.Id;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await service.AddModsAsync(favouritesId, [favourite.Id], [], cancellationToken);

        ModGroupChangeResult refusedResult = await service.AddModsAsync(favouritesId, [newMod.Id], [], cancellationToken);
        bool isUnchanged = service.IsFavourite(favourite.Id) && !service.IsFavourite(newMod.Id);
        ModGroupChangeResult agreedResult = await service.AddModsAsync(favouritesId, [newMod.Id], [favourite.Id], cancellationToken);

        Assert.Equal(ModGroupChangeOutcome.Overlaps, refusedResult.Outcome);
        Assert.Equal("Favourite", Assert.Single(refusedResult.OverlappingMembers).Name);
        Assert.Empty(refusedResult.ClashingMods);
        Assert.True(isUnchanged);
        Assert.Equal(ModGroupChangeOutcome.Done, agreedResult.Outcome);
        Assert.True(service.IsFavourite(newMod.Id));
        Assert.False(service.IsFavourite(favourite.Id));
    }

    [Fact]
    public async Task NamesTheModsThatCannotBeAddedTogether()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ModGroupService service = await StartServiceAsync(host);
        Mod first = await TestMod.Factory.Create("First").UploadAndCommitAsync(host);
        Mod second = await UploadCopyAsync(host, first, "Second");

        ModGroupChangeResult result = await service.AddModsAsync(service.Favourites!.Id, [first.Id, second.Id], [], TestContext.Current.CancellationToken);

        Assert.Equal(ModGroupChangeOutcome.Overlaps, result.Outcome);
        Assert.Empty(result.OverlappingMembers);
        Assert.Equal(["First", "Second"], result.ClashingMods.Select(mod => mod.Name).Order());
        Assert.Empty(service.Favourites!.Members);
    }

    [Fact]
    public async Task SaysWhenTheModIsGone()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ModGroupService service = await StartServiceAsync(host);
        Mod mod = await TestMod.Factory.Create("Deleted mod").UploadAndCommitAsync(host);
        using HttpResponseMessage response = await host.SendAsync(new DeleteModRequest(mod.Id));

        ModGroupChangeResult result = await service.AddModsAsync(service.Favourites!.Id, [mod.Id], [], TestContext.Current.CancellationToken);

        Assert.Equal(ModGroupChangeOutcome.Gone, result.Outcome);
    }

    [Fact]
    public async Task ChangesNothingWithoutAnApi()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        FakeApiDiscovery discovery = CreateDiscovery(host);
        ModGroupService service = CreateService(host, discovery, new EventBus(null, exception => throw exception));
        await service.RefreshAsync(discovery.Api!, TestContext.Current.CancellationToken);
        Mod mod = await TestMod.Factory.Create("Mod").UploadAndCommitAsync(host);
        discovery.Api = null;

        ModGroupChangeResult result = await service.AddModsAsync(service.Favourites!.Id, [mod.Id], [], TestContext.Current.CancellationToken);

        Assert.Equal(ModGroupChangeOutcome.NotConnected, result.Outcome);
        Assert.Empty(Assert.Single(await host.GetModGroupsAsync()).Members);
    }

    /// <summary>
    /// A request to an Api that is gone can take its whole time limit, so the change is not even sent, also while another request still waits for its answer.
    /// </summary>
    [Fact]
    public async Task NoticesThatTheApiIsGoneWithoutSendingTheChange()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        FakeApiDiscovery discovery = CreateDiscovery(host);
        SilentApiHandler handler = new SilentApiHandler();
        using HttpClient silentClient = new HttpClient(handler);
        ModGroupClient client = new ModGroupClient(new FakeHttpClientFactory(silentClient));
        ModGroupService service = new ModGroupService(client, new InMemoryModGroupCache(), discovery, new EventBus(null, exception => throw exception));
        using CancellationTokenSource waitingRequest = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        Task refresh = service.RefreshAsync(discovery.Api!, waitingRequest.Token);
        await handler.FirstRequest.Task;
        discovery.IsApiGone = true;

        // The limit only ends the test when the change waits for the other request after all.
        ModGroupChangeResult result = await service.AddModsAsync(Guid.NewGuid(), [Guid.NewGuid()], [], TestContext.Current.CancellationToken)
            .WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);

        Assert.Equal(ModGroupChangeOutcome.NotConnected, result.Outcome);
        Assert.Equal(1, handler.RequestCount);
        await waitingRequest.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => refresh);
    }

    [Fact]
    public async Task SaysWhenTheApiCannotBeReached()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        FakeApiDiscovery discovery = CreateDiscovery(host);
        using HttpClient brokenClient = new HttpClient(new UnreachableApiHandler());
        ModGroupClient client = new ModGroupClient(new FakeHttpClientFactory(brokenClient));
        ModGroupService service = new ModGroupService(client, new InMemoryModGroupCache(), discovery, new EventBus(null, exception => throw exception));

        ModGroupChangeResult result = await service.AddModsAsync(Guid.NewGuid(), [Guid.NewGuid()], [], TestContext.Current.CancellationToken);

        Assert.Equal(ModGroupChangeOutcome.Failed, result.Outcome);
    }

    [Fact]
    public async Task ShowsWhatWasRemovedWhenRemovingSeveralModsFailsPartway()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod first = await TestMod.Factory.Create("First").UploadAndCommitAsync(host);
        Mod second = await TestMod.Factory.Create("Second").UploadAndCommitAsync(host);
        FakeApiDiscovery discovery = CreateDiscovery(host);
        using HttpClient client = host.CreateClient(new FailingRemovalHandler(second.Id));
        ModGroupService service = new ModGroupService(
            new ModGroupClient(new FakeHttpClientFactory(client)), new InMemoryModGroupCache(), discovery, new EventBus(null, exception => throw exception));
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await service.RefreshAsync(discovery.Api!, cancellationToken);
        Guid favouritesId = service.Favourites!.Id;
        await service.AddModsAsync(favouritesId, [first.Id, second.Id], [], cancellationToken);

        ModGroupChangeResult result = await service.RemoveModsAsync(favouritesId, [first.Id, second.Id], cancellationToken);

        Assert.Equal(ModGroupChangeOutcome.Failed, result.Outcome);
        Assert.False(service.IsFavourite(first.Id));
        Assert.True(service.IsFavourite(second.Id));
    }

    [Fact]
    public async Task ReadsAChangeMadeOnAnotherDeviceAndOnlyThenTellsTheApp()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        EventBus eventBus = new EventBus(null, exception => throw exception);
        ModGroupService service = CreateService(host, CreateDiscovery(host), eventBus);
        Mod mod = await TestMod.Factory.Create("Mod").UploadAndCommitAsync(host);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await service.TryRefreshAsync(cancellationToken);
        List<ModGroupsChanged> published = [];
        using IDisposable subscription = eventBus.Subscribe<ModGroupsChanged>(published.Add);

        bool wasReadUnchanged = await service.TryRefreshAsync(cancellationToken);
        int publishedWhileUnchanged = published.Count;
        using HttpResponseMessage response = await host.SendAsync(new AddModsToGroupRequest(service.Favourites!.Id, [mod.Id]));
        bool wasReadChanged = await service.TryRefreshAsync(cancellationToken);

        Assert.True(wasReadUnchanged);
        Assert.Equal(0, publishedWhileUnchanged);
        Assert.True(wasReadChanged);
        Assert.True(service.IsFavourite(mod.Id));
        Assert.Single(published);
    }

    [Fact]
    public async Task KeepsTheFavouritesWhenTheyCannotBeReadAgain()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        FakeApiDiscovery discovery = CreateDiscovery(host);
        ModGroupService service = CreateService(host, discovery, new EventBus(null, exception => throw exception));
        Mod mod = await TestMod.Factory.Create("Mod").UploadAndCommitAsync(host);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await service.TryRefreshAsync(cancellationToken);
        await service.AddModsAsync(service.Favourites!.Id, [mod.Id], [], cancellationToken);

        discovery.Api = null;
        bool wasReadWithoutApi = await service.TryRefreshAsync(cancellationToken);
        discovery.Api = new DiscoveredApi("Test Api", host.Client.BaseAddress!);
        using HttpClient brokenClient = new HttpClient(new UnreachableApiHandler());
        ModGroupService disconnectedService = new ModGroupService(
            new ModGroupClient(new FakeHttpClientFactory(brokenClient)), new InMemoryModGroupCache(), discovery, new EventBus(null, exception => throw exception));
        bool wasReadFromBrokenApi = await disconnectedService.TryRefreshAsync(cancellationToken);

        Assert.False(wasReadWithoutApi);
        Assert.True(service.IsFavourite(mod.Id));
        Assert.False(wasReadFromBrokenApi);
    }

    private static async Task<ModGroupService> StartServiceAsync(ApiTestHost host)
    {
        FakeApiDiscovery discovery = CreateDiscovery(host);
        ModGroupService service = CreateService(host, discovery, new EventBus(null, exception => throw exception));
        await service.RefreshAsync(discovery.Api!, TestContext.Current.CancellationToken);

        return service;
    }

    private static ModGroupService CreateService(ApiTestHost host, FakeApiDiscovery discovery, EventBus eventBus) =>
        new ModGroupService(new ModGroupClient(new FakeHttpClientFactory(host.Client)), new InMemoryModGroupCache(), discovery, eventBus);

    private static FakeApiDiscovery CreateDiscovery(ApiTestHost host) =>
        new FakeApiDiscovery { Api = new DiscoveredApi("Test Api", host.Client.BaseAddress!) };

    // A mod with the same game files under another name.
    private static async Task<Mod> UploadCopyAsync(ApiTestHost host, Mod mod, string name)
    {
        using HttpResponseMessage response = await host.SendAsync(new DuplicateModRequest(mod.Id, new ModDuplicate { Name = name }));

        return await ApiTestHost.ReadJsonAsync<Mod>(response);
    }

    /// <summary>
    /// Plays an app's search for the Api: the test says which one was found.
    /// </summary>
    private sealed class FakeApiDiscovery : IApiDiscovery
    {
        public ApiDiscoveryState State => Api is null ? ApiDiscoveryState.NotFound : ApiDiscoveryState.Found;

        public DiscoveredApi? Api { get; set; }

        public DiscoveredApi? AnsweringApi => Api;

        /// <summary>
        /// Whether the Api went away; the app only notices when it checks the connection.
        /// </summary>
        public bool IsApiGone { get; set; }

        public Task CheckConnectionAsync()
        {
            if (IsApiGone)
                Api = null;

            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// The connection breaks when one mod is taken out of a group; every other request reaches the Api.
    /// </summary>
    private sealed class FailingRemovalHandler : DelegatingHandler
    {
        private readonly Guid _modId;

        public FailingRemovalHandler(Guid modId)
        {
            _modId = modId;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            bool isFailingRemoval = request.Method == HttpMethod.Delete && request.RequestUri!.AbsolutePath.Contains(_modId.ToString(), StringComparison.OrdinalIgnoreCase);

            return isFailingRemoval ? throw new HttpRequestException("The connection broke.") : base.SendAsync(request, cancellationToken);
        }
    }

    /// <summary>
    /// Never answers, like the address of a computer that drops the requests.
    /// </summary>
    private sealed class SilentApiHandler : HttpMessageHandler
    {
        private int _requestCount;

        public int RequestCount => _requestCount;

        /// <summary>
        /// Completed once a request waits for its answer.
        /// </summary>
        public TaskCompletionSource FirstRequest { get; } = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _requestCount);
            FirstRequest.TrySetResult();
            await Task.Delay(Timeout.Infinite, cancellationToken);

            throw new InvalidOperationException("The wait only ends when the request is cancelled.");
        }
    }

    private sealed class UnreachableApiHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new HttpRequestException("The Api is off.");
    }
}
