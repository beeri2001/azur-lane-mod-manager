using System.Net;
using AzurLaneModManager.Api.Endpoints.Server;
using AzurLaneModManager.Api.Server;
using AzurLaneModManager.ApiContract.Requests;
using AzurLaneModManager.ApiContract.Requests.Server;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Api.Tests.Server;

// Not through ApiTestHost: the Api's Program runs its server there and acts on the request, and a restart would build a server that reads the real settings, outside
//  the test's data directory.
// So the endpoints run on a test server of their own, and the tests check what the server was asked.
public sealed class ServerEndingTests : IAsyncDisposable
{
    private readonly WebApplication _application;
    private readonly HttpClient _client;

    public ServerEndingTests()
    {
        WebApplicationBuilder builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton<ServerEndingService>();

        _application = builder.Build();
        new StopServerEndpoint().Map(_application);
        new RestartServerEndpoint().Map(_application);
        _application.StartAsync().GetAwaiter().GetResult();
        _client = _application.GetTestClient();
    }

    private Task<ServerEnding> Requested =>
        _application.Services.GetRequiredService<ServerEndingService>().Requested;

    [Fact]
    public async Task AStopRequestIsAcceptedAndAsksTheServerToStop()
    {
        using HttpResponseMessage response = await SendAsync(new StopServerRequest());

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal(ServerEnding.Stop, await Requested.WaitAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ARestartRequestIsAcceptedAndAsksTheServerToRestart()
    {
        using HttpResponseMessage response = await SendAsync(new RestartServerRequest());

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal(ServerEnding.Restart, await Requested.WaitAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public void NothingIsAskedOfTheServerUntilARequestComes() =>
        Assert.False(Requested.IsCompleted);

    // The server is already ending as the first request asked; a later request is accepted too, but changes nothing.
    [Fact]
    public async Task TheFirstRequestCounts()
    {
        using HttpResponseMessage restartResponse = await SendAsync(new RestartServerRequest());
        using HttpResponseMessage stopResponse = await SendAsync(new StopServerRequest());

        Assert.Equal(HttpStatusCode.Accepted, restartResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, stopResponse.StatusCode);
        Assert.Equal(ServerEnding.Restart, await Requested.WaitAsync(TestContext.Current.CancellationToken));
    }

    // A host waiting for a request to a server it has released is not left waiting.
    [Fact]
    public async Task ReleasingTheServiceWithoutARequestCancelsTheWait()
    {
        ServerEndingService service = new ServerEndingService();
        Task<ServerEnding> requested = service.Requested;

        service.Dispose();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => requested);
    }

    public async ValueTask DisposeAsync()
    {
        _client.Dispose();
        await _application.DisposeAsync();
    }

    private Task<HttpResponseMessage> SendAsync(ApiRequest request) =>
        _client.SendAsync(request.ToHttpRequest(_client.BaseAddress!), TestContext.Current.CancellationToken);
}
