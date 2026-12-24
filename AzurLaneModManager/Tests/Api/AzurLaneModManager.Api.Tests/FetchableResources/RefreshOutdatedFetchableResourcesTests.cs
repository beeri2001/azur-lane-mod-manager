using AzurLaneModManager.Api.FetchableResources;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests.FetchableResources;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AzurLaneModManager.Api.Tests.FetchableResources;

// The test host's client answers as if GitHub could not be reached, so every resource's fetch is unreachable.
public sealed class RefreshOutdatedFetchableResourcesTests
{
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task FetchesTheResourcesNotFetchedYetAndAnswersWithHowEachFetchEnded()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);

        using HttpResponseMessage response = await host.SendAsync(new RefreshOutdatedFetchableResourcesRequest());
        FetchableResourceVersions versions = await ApiTestHost.ReadJsonAsync<FetchableResourceVersions>(response);

        Assert.Equal(FetchableResourceFetchOutcome.Unreachable, versions.LastFetches[FetchableResourceNames.Ships].Outcome);
        Assert.Equal(FetchableResourceFetchOutcome.Unreachable, versions.LastFetches[FetchableResourceNames.Characters].Outcome);
    }

    // An import that no longer waits for a slow fetch: the next one finds what it brought, instead of starting it over.
    [Fact]
    public async Task FinishesTheFetchWhenTheAppNoLongerWaitsForIt()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        using TemporaryDirectory directory = new TemporaryDirectory();
        SlowGitHubHandler gitHub = new SlowGitHubHandler();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path, services => UseGitHub(services, gitHub));
        using CancellationTokenSource waitCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        using HttpRequestMessage request = new RefreshOutdatedFetchableResourcesRequest().ToHttpRequest(host.Client.BaseAddress!);
        Task<HttpResponseMessage> abandoned = host.Client.SendAsync(request, waitCancellation.Token);
        await gitHub.FirstRequested.WaitAsync(WaitTimeout, cancellationToken);

        await waitCancellation.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => abandoned);
        gitHub.Answer();
        // Waits for the round that runs already.
        using HttpResponseMessage response = await host.SendAsync(new RefreshOutdatedFetchableResourcesRequest());

        Assert.False(gitHub.WasCutOff);
    }

    private static void UseGitHub(IServiceCollection services, HttpMessageHandler gitHub)
    {
        services.RemoveAll<GitHubFetchableResourceClient>();
        services.AddSingleton(serviceProvider => new GitHubFetchableResourceClient(new FakeHttpClientFactory(new HttpClient(gitHub)), serviceProvider.GetRequiredService<FetchableResourceSettings>()));
    }

    // Keeps every request waiting until the test calls Answer, then cannot be reached.
    private sealed class SlowGitHubHandler : HttpMessageHandler
    {
        private readonly TaskCompletionSource _firstRequested = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _answered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        private volatile bool _wasCutOff;

        public Task FirstRequested => _firstRequested.Task;

        public bool WasCutOff => _wasCutOff;

        public void Answer() =>
            _answered.TrySetResult();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            _firstRequested.TrySetResult();
            try
            {
                await _answered.Task.WaitAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                _wasCutOff = true;

                throw;
            }

            throw new HttpRequestException("The test's GitHub cannot be reached.");
        }
    }
}
