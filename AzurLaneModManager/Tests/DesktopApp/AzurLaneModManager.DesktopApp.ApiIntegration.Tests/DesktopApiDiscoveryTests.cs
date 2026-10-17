using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.ApiSearch;
using AzurLaneModManager.DesktopApp.ApiIntegration.Tests.Support;
using AzurLaneModManager.Events;
using AzurLaneModManager.Settings;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Tests;

public sealed class DesktopApiDiscoveryTests : IDisposable
{
    // Long enough for a test server to start on a busy machine; a test that finds its Api ends as soon as it answers.
    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(15);
    // A started Api that never answers is given up on after this.
    private static readonly TimeSpan ShortStartTimeout = TimeSpan.FromSeconds(1);
    // The test servers are on this PC: an answer comes at once, or the port is closed.
    private static readonly TimeSpan VerifyTimeout = TimeSpan.FromSeconds(3);

    private readonly LocalPorts _localPorts = new LocalPorts();
    private readonly InMemorySettingsStore _settingsStore = new InMemorySettingsStore();
    private readonly Lock _statesLock = new Lock();
    private readonly List<ApiDiscoveryState> _publishedStates = [];
    private readonly List<ApiIdentityChecker> _identityCheckers = [];

    public void Dispose()
    {
        foreach (ApiIdentityChecker identityChecker in _identityCheckers)
            identityChecker.Dispose();
    }

    [Fact]
    public async Task FindsTheApiOnThisPc()
    {
        int port = _localPorts.FindFree();
        await using IdentityServer api = await IdentityServer.Factory.StartApiAsync(port);
        await using FakeShippedApiLauncher launcher = FakeShippedApiLauncher.Factory.Missing();
        FakeNetworkBrowser network = new FakeNetworkBrowser();
        DesktopApiDiscovery discovery = CreateDiscovery(port, network, launcher, StartTimeout);

        await discovery.SearchAsync();

        Assert.Equal(ApiDiscoveryState.Found, discovery.State);
        Assert.Equal(api.BaseUri, discovery.Api?.BaseUri);
        Assert.Equal(0, network.BrowseCount);
        Assert.Equal(0, launcher.StartCount);
        Assert.Equal([ApiDiscoveryState.Searching, ApiDiscoveryState.Found], GetPublishedStates());
    }

    [Fact]
    public async Task UsesTheSavedAddressBeforeThisPc()
    {
        int localPort = _localPorts.FindFree();
        await using IdentityServer localApi = await IdentityServer.Factory.StartApiAsync(localPort);
        await using IdentityServer savedApi = await IdentityServer.Factory.StartApiAsync(_localPorts.FindFree());
        _settingsStore.Write(Setting.ApiAddress, savedApi.BaseUri.ToString());
        await using FakeShippedApiLauncher launcher = FakeShippedApiLauncher.Factory.Missing();
        DesktopApiDiscovery discovery = CreateDiscovery(localPort, new FakeNetworkBrowser(), launcher, StartTimeout);

        await discovery.SearchAsync();

        Assert.Equal(savedApi.BaseUri, discovery.Api?.BaseUri);
    }

    [Fact]
    public async Task FindsAnApiThatTheNetworkAdvertises()
    {
        await using IdentityServer otherProgram = await IdentityServer.Factory.StartOtherProgramAsync(_localPorts.FindFree());
        await using IdentityServer networkApi = await IdentityServer.Factory.StartApiAsync(_localPorts.FindFree());
        Uri unreachableUri = _localPorts.UriOf(_localPorts.FindFree());
        await using FakeShippedApiLauncher launcher = FakeShippedApiLauncher.Factory.Missing();
        FakeNetworkBrowser network = new FakeNetworkBrowser(unreachableUri, otherProgram.BaseUri, networkApi.BaseUri);
        DesktopApiDiscovery discovery = CreateDiscovery(_localPorts.FindFree(), network, launcher, StartTimeout);

        await discovery.SearchAsync();

        Assert.Equal(ApiDiscoveryState.Found, discovery.State);
        Assert.Equal(networkApi.BaseUri, discovery.Api?.BaseUri);
        Assert.Equal(0, launcher.StartCount);
    }

    [Fact]
    public async Task StartsTheShippedApiWhenNoneAnswers()
    {
        int localPort = _localPorts.FindFree();
        await using FakeShippedApiLauncher launcher = FakeShippedApiLauncher.Factory.AnsweringOn(localPort);
        DesktopApiDiscovery discovery = CreateDiscovery(localPort, new FakeNetworkBrowser(), launcher, StartTimeout);

        await discovery.SearchAsync();

        Assert.Equal(ApiDiscoveryState.Found, discovery.State);
        Assert.Equal(_localPorts.UriOf(localPort), discovery.Api?.BaseUri);
        Assert.Equal(1, launcher.StartCount);
        Assert.Equal([ApiDiscoveryState.Searching, ApiDiscoveryState.Starting, ApiDiscoveryState.Found], GetPublishedStates());
    }

    [Fact]
    public async Task IsNotFoundWithoutAShippedApi()
    {
        await using FakeShippedApiLauncher launcher = FakeShippedApiLauncher.Factory.Missing();
        DesktopApiDiscovery discovery = CreateDiscovery(_localPorts.FindFree(), new FakeNetworkBrowser(), launcher, StartTimeout);

        await discovery.SearchAsync();

        Assert.Equal(ApiDiscoveryState.NotFound, discovery.State);
        Assert.Null(discovery.Api);
        Assert.Equal([ApiDiscoveryState.Searching, ApiDiscoveryState.NotFound], GetPublishedStates());
    }

    [Fact]
    public async Task IsNotFoundWhenTheStartedApiNeverAnswers()
    {
        await using FakeShippedApiLauncher launcher = FakeShippedApiLauncher.Factory.NeverAnswering();
        DesktopApiDiscovery discovery = CreateDiscovery(_localPorts.FindFree(), new FakeNetworkBrowser(), launcher, ShortStartTimeout);

        await discovery.SearchAsync();

        Assert.Equal(ApiDiscoveryState.NotFound, discovery.State);
        Assert.Equal([ApiDiscoveryState.Searching, ApiDiscoveryState.Starting, ApiDiscoveryState.NotFound], GetPublishedStates());
    }

    [Fact]
    public async Task UsesAndRemembersATypedAddressThatAnswers()
    {
        int port = _localPorts.FindFree();
        await using IdentityServer api = await IdentityServer.Factory.StartApiAsync(port);
        await using FakeShippedApiLauncher launcher = FakeShippedApiLauncher.Factory.Missing();
        DesktopApiDiscovery discovery = CreateDiscovery(_localPorts.FindFree(), new FakeNetworkBrowser(), launcher, StartTimeout);

        bool used = await discovery.UseAddressAsync($"127.0.0.1:{port}");

        Assert.True(used);
        Assert.Equal(ApiDiscoveryState.Found, discovery.State);
        Assert.Equal(api.BaseUri, discovery.Api?.BaseUri);
        Assert.Equal(api.BaseUri.ToString(), _settingsStore.Read(Setting.ApiAddress));
    }

    [Fact]
    public async Task RefusesATypedAddressThatIsNotTheApi()
    {
        int port = _localPorts.FindFree();
        await using IdentityServer otherProgram = await IdentityServer.Factory.StartOtherProgramAsync(port);
        await using FakeShippedApiLauncher launcher = FakeShippedApiLauncher.Factory.Missing();
        DesktopApiDiscovery discovery = CreateDiscovery(_localPorts.FindFree(), new FakeNetworkBrowser(), launcher, StartTimeout);

        bool used = await discovery.UseAddressAsync($"127.0.0.1:{port}");

        Assert.False(used);
        Assert.Equal(ApiDiscoveryState.NotStarted, discovery.State);
        Assert.Null(_settingsStore.Read(Setting.ApiAddress));
    }

    [Fact]
    public async Task EndsAsNotFoundWhenAStepFails()
    {
        await using FakeShippedApiLauncher launcher = FakeShippedApiLauncher.Factory.Missing();
        DesktopApiDiscovery discovery = CreateDiscovery(_localPorts.FindFree(), new FailingNetworkBrowser(), launcher, StartTimeout);

        await Assert.ThrowsAsync<InvalidOperationException>(discovery.SearchAsync);

        Assert.Equal(ApiDiscoveryState.NotFound, discovery.State);
        Assert.Equal([ApiDiscoveryState.Searching, ApiDiscoveryState.NotFound], GetPublishedStates());
    }

    [Fact]
    public async Task ATypedAddressOvertakesTheSearchWithoutStartingTheShippedApi()
    {
        int port = _localPorts.FindFree();
        await using IdentityServer api = await IdentityServer.Factory.StartApiAsync(port);
        await using FakeShippedApiLauncher launcher = FakeShippedApiLauncher.Factory.NeverAnswering();
        BlockingNetworkBrowser network = new BlockingNetworkBrowser();
        DesktopApiDiscovery discovery = CreateDiscovery(_localPorts.FindFree(), network, launcher, StartTimeout);

        Task search = discovery.SearchAsync();
        await network.Browsing;
        bool used = await discovery.UseAddressAsync($"127.0.0.1:{port}");
        network.Finish();
        await search;

        Assert.True(used);
        Assert.Equal(ApiDiscoveryState.Found, discovery.State);
        Assert.Equal(api.BaseUri, discovery.Api?.BaseUri);
        Assert.Equal(0, launcher.StartCount);
        Assert.Equal([ApiDiscoveryState.Searching, ApiDiscoveryState.Found], GetPublishedStates());
    }

    private DesktopApiDiscovery CreateDiscovery(int localPort, IApiNetworkBrowser network, FakeShippedApiLauncher launcher, TimeSpan startTimeout)
    {
        EventBus eventBus = new EventBus(null, exception => throw exception);
        eventBus.Subscribe<ApiDiscoveryStateChanged>(RecordState);
        ApiSearchSettings searchSettings = new ApiSearchSettings(_localPorts.UriOf(localPort), VerifyTimeout, TimeSpan.Zero, startTimeout);
        ApiIdentityChecker identityChecker = new ApiIdentityChecker();
        _identityCheckers.Add(identityChecker);
        SavedApiAddress savedAddress = new SavedApiAddress(_settingsStore, new ApiAddressParser(), identityChecker);

        return new DesktopApiDiscovery(new ApiSearchState(eventBus), savedAddress, identityChecker, network, launcher, searchSettings);
    }

    private void RecordState(ApiDiscoveryStateChanged change)
    {
        lock (_statesLock)
            _publishedStates.Add(change.State);
    }

    private List<ApiDiscoveryState> GetPublishedStates()
    {
        lock (_statesLock)
            return _publishedStates.ToList();
    }
}
