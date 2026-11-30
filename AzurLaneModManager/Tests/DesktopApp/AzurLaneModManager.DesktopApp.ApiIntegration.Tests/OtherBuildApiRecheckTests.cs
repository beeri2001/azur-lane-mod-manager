using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.ApiSearch.Identity;
using AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Tests.Support;
using AzurLaneModManager.Events;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Tests;

public sealed class OtherBuildApiRecheckTests : IDisposable
{
    // The test servers are on this PC: an answer comes at once, or the port is closed.
    private static readonly TimeSpan VerifyTimeout = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(50);
    // Only how long a test waits before it fails; a passing test ends as soon as the recheck does.
    private static readonly TimeSpan TestTimeout = TimeSpan.FromSeconds(30);

    private readonly LocalPorts _localPorts = new LocalPorts();
    private readonly HttpClient _httpClient = new HttpClient();
    private readonly ApiIdentityChecker _identityChecker;
    private readonly ApiBuildChecker _buildChecker;
    private readonly ApiSearchState _searchState = new ApiSearchState(new EventBus(null, exception => throw exception));

    public OtherBuildApiRecheckTests()
    {
        FakeHttpClientFactory httpClientFactory = new FakeHttpClientFactory(_httpClient);
        _identityChecker = new ApiIdentityChecker(httpClientFactory);
        _buildChecker = new ApiBuildChecker(new AppBuild(), httpClientFactory);
    }

    public void Dispose() =>
        _httpClient.Dispose();

    // The mod server was updated (it stops and comes back as the app's own build), or a new desktop app started while its old mod server still ran.
    [Fact]
    public async Task UsesTheApiOnceItIsOfTheAppsOwnBuild()
    {
        int port = _localPorts.FindFree();
        DiscoveredApi otherBuildApi = new DiscoveredApi(AppIdentity.Name, _localPorts.UriOf(port));
        ReportOtherVersion(otherBuildApi);
        OtherBuildApiRecheck recheck = CreateRecheck();
        Task recheckTask;
        await using (await IdentityServer.Factory.StartOtherBuildAsync(port))
        {
            recheckTask = recheck.RecheckAsync(otherBuildApi);
        }

        await using IdentityServer updatedApi = await IdentityServer.Factory.StartApiAsync(port);
        await recheckTask.WaitAsync(TestTimeout, TestContext.Current.CancellationToken);

        Assert.Equal(ApiDiscoveryState.Found, _searchState.State);
        Assert.Same(otherBuildApi, _searchState.Api);
    }

    [Fact]
    public async Task StopsWhenTheSearchNoLongerEndedWithThatApi()
    {
        int port = _localPorts.FindFree();
        await using IdentityServer api = await IdentityServer.Factory.StartOtherBuildAsync(port);
        DiscoveredApi otherBuildApi = new DiscoveredApi(AppIdentity.Name, api.BaseUri);
        ReportOtherVersion(otherBuildApi);
        OtherBuildApiRecheck recheck = CreateRecheck();
        Task recheckTask = recheck.RecheckAsync(otherBuildApi);

        _searchState.BeginSearch();
        await recheckTask.WaitAsync(TestTimeout, TestContext.Current.CancellationToken);

        Assert.Equal(ApiDiscoveryState.Searching, _searchState.State);
    }

    private void ReportOtherVersion(DiscoveredApi otherBuildApi)
    {
        int searchId = _searchState.BeginSearch();
        _searchState.TryReportOtherVersion(searchId, otherBuildApi);
    }

    private OtherBuildApiRecheck CreateRecheck()
    {
        ApiSearchSettings searchSettings = new ApiSearchSettings(_localPorts.UriOf(_localPorts.FindFree()), VerifyTimeout, TimeSpan.Zero, TimeSpan.Zero);

        return new OtherBuildApiRecheck(_searchState, _identityChecker, _buildChecker, searchSettings, Interval);
    }
}
