using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiSearch.Addresses;
using AzurLaneModManager.ApiSearch.Connection;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.ApiSearch.Identity;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Tests.Support;
using AzurLaneModManager.Events;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Tests;

public sealed class ApiRestarterTests : IDisposable
{
    // The test servers are on this PC: an answer comes at once, or the port is closed.
    private static readonly TimeSpan VerifyTimeout = TimeSpan.FromSeconds(3);
    // Only how long a test waits before it fails; a passing test ends as soon as the restart does.
    private static readonly TimeSpan TestTimeout = TimeSpan.FromSeconds(30);
    // Past the restarter's wait for the old mod server to stop.
    private static readonly TimeSpan StopWait = TimeSpan.FromSeconds(1);

    private readonly LocalPorts _localPorts = new LocalPorts();
    private readonly InMemorySettingsStore _settingsStore = new InMemorySettingsStore();
    private readonly HttpClient _httpClient = new HttpClient();
    private readonly SignallingTimeProvider _timeProvider = new SignallingTimeProvider();
    private readonly EventBus _eventBus = new EventBus(null, exception => throw exception);
    private readonly Lock _restartsLock = new Lock();
    private readonly List<Uri?> _publishedRestarts = [];

    public ApiRestarterTests()
    {
        _eventBus.Subscribe<ApiRestartChanged>(RecordRestart);
    }

    public void Dispose() =>
        _httpClient.Dispose();

    [Fact]
    public async Task UsesTheRestartedApiOnceItAnswersAgain()
    {
        int port = _localPorts.FindFree();
        await using IdentityServer api = await IdentityServer.Factory.StartApiAsync(port);
        await using FakeShippedApiLauncher launcher = FakeShippedApiLauncher.Factory.Missing();
        DesktopApiDiscovery discovery = CreateDiscovery(port, new FakeNetworkBrowser(), launcher);
        await discovery.SearchAsync();
        ApiRestarter restarter = CreateRestarter(discovery, returnTimeout: TestTimeout);

        Task restart = restarter.RestartAsync();
        await using IdentityServer restartedApi = await RestartAsync(restart, api, port);
        await restart.WaitAsync(TestTimeout, TestContext.Current.CancellationToken);

        Assert.Equal(ApiDiscoveryState.Found, discovery.State);
        Assert.Equal(restartedApi.BaseUri, discovery.Api?.BaseUri);
        Assert.Equal(0, launcher.StartCount);
    }

    // The restarted Api read its settings again, and listens on another port now.
    [Fact]
    public async Task FindsTheRestartedApiOnAnotherPort()
    {
        await using IdentityServer api = await IdentityServer.Factory.StartApiAsync(_localPorts.FindFree());
        int newPort = _localPorts.FindFree();
        await using FakeShippedApiLauncher launcher = FakeShippedApiLauncher.Factory.Missing();
        DesktopApiDiscovery discovery = CreateDiscovery(_localPorts.FindFree(), new FakeNetworkBrowser(_localPorts.UriOf(newPort)), launcher);
        await discovery.UseAddressAsync(api.BaseUri.Authority);
        ApiRestarter restarter = CreateRestarter(discovery, returnTimeout: TimeSpan.Zero);

        Task restart = restarter.RestartAsync();
        await using IdentityServer restartedApi = await RestartAsync(restart, api, newPort);
        await restart.WaitAsync(TestTimeout, TestContext.Current.CancellationToken);

        Assert.Equal(ApiDiscoveryState.Found, discovery.State);
        Assert.Equal(restartedApi.BaseUri, discovery.Api?.BaseUri);
    }

    [Fact]
    public async Task SaysWhichApiRestartsUntilItIsFoundAgain()
    {
        int port = _localPorts.FindFree();
        await using IdentityServer api = await IdentityServer.Factory.StartApiAsync(port);
        await using FakeShippedApiLauncher launcher = FakeShippedApiLauncher.Factory.Missing();
        DesktopApiDiscovery discovery = CreateDiscovery(port, new FakeNetworkBrowser(), launcher);
        await discovery.SearchAsync();
        ApiRestarter restarter = CreateRestarter(discovery, returnTimeout: TestTimeout);

        Task restart = restarter.RestartAsync();
        await using IdentityServer restartedApi = await RestartAsync(restart, api, port);
        await restart.WaitAsync(TestTimeout, TestContext.Current.CancellationToken);

        Assert.Equal([api.BaseUri, null], GetPublishedRestarts());
    }

    [Fact]
    public async Task DoesNothingWithoutAFoundApi()
    {
        await using FakeShippedApiLauncher launcher = FakeShippedApiLauncher.Factory.Missing();
        DesktopApiDiscovery discovery = CreateDiscovery(_localPorts.FindFree(), new FakeNetworkBrowser(), launcher);
        ApiRestarter restarter = CreateRestarter(discovery, returnTimeout: TestTimeout);

        await restarter.RestartAsync();

        Assert.Equal(ApiDiscoveryState.NotStarted, discovery.State);
        Assert.Empty(GetPublishedRestarts());
    }

    // Does what the mod server's program does on a restart: once the restart was asked for, the old server stops and a new one starts, on newPort.
    // Only then does the restarter's wait end, so it never finds the old server still answering.
    private async Task<IdentityServer> RestartAsync(Task restart, IdentityServer api, int newPort)
    {
        await WhileRestartingAsync(restart, api.RestartRequested);
        await api.StopAsync();
        await api.DisposeAsync();
        IdentityServer restartedApi = await IdentityServer.Factory.StartApiAsync(newPort);

        await WhileRestartingAsync(restart, _timeProvider.TimerCreated);
        _timeProvider.Advance(StopWait);

        return restartedApi;
    }

    // Waits for step; a restart that failed before it got there fails the test with its own exception, not with a timeout.
    private static async Task WhileRestartingAsync(Task restart, Task step)
    {
        Task finished = await Task.WhenAny(step, restart).WaitAsync(TestTimeout, TestContext.Current.CancellationToken);
        if (finished == restart)
            await restart;

        await step.WaitAsync(TestTimeout, TestContext.Current.CancellationToken);
    }

    private DesktopApiDiscovery CreateDiscovery(int localPort, IApiNetworkBrowser network, FakeShippedApiLauncher launcher)
    {
        ApiSearchSettings searchSettings = new ApiSearchSettings(_localPorts.UriOf(localPort), VerifyTimeout, TimeSpan.Zero, TestTimeout);
        FakeHttpClientFactory httpClientFactory = new FakeHttpClientFactory(_httpClient);
        ApiIdentityChecker identityChecker = new ApiIdentityChecker(httpClientFactory);
        SavedApiAddress savedAddress = new SavedApiAddress(_settingsStore, new ApiAddressParser(), identityChecker);
        ApiBuildChecker buildChecker = new ApiBuildChecker(new AppBuild(), httpClientFactory);

        ApiSearchState searchState = new ApiSearchState(_eventBus);
        ApiConnectionCheck connectionCheck = new ApiConnectionCheck(searchState, identityChecker, _eventBus);

        return new DesktopApiDiscovery(searchState, savedAddress, identityChecker, buildChecker, network, launcher, searchSettings, connectionCheck);
    }

    private ApiRestarter CreateRestarter(DesktopApiDiscovery discovery, TimeSpan returnTimeout)
    {
        FakeHttpClientFactory httpClientFactory = new FakeHttpClientFactory(_httpClient);
        ApiSearchSettings searchSettings = new ApiSearchSettings(_localPorts.UriOf(_localPorts.FindFree()), VerifyTimeout, TimeSpan.Zero, TimeSpan.Zero);

        return new ApiRestarter(
            discovery,
            new ApiRequestSender(httpClientFactory),
            new ApiIdentityChecker(httpClientFactory),
            searchSettings,
            _eventBus,
            _timeProvider,
            returnTimeout);
    }

    private void RecordRestart(ApiRestartChanged change)
    {
        lock (_restartsLock)
            _publishedRestarts.Add(change.RestartingBaseUri);
    }

    private List<Uri?> GetPublishedRestarts()
    {
        lock (_restartsLock)
            return _publishedRestarts.ToList();
    }
}
