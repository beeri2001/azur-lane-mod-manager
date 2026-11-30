using System.Net;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Requests.Server;
using AzurLaneModManager.ApiContract.Requests.Versions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Tests.Support;

/// <summary>
/// A web server on this PC that only answers the Api's identity request, with the Api's name or with another one (a program that is not the Api), and, like the
///  Api, which build it is: the tests' own, or another.
/// It accepts a restart too, but does not restart: the test stops it and starts the new one itself.
/// </summary>
public sealed class IdentityServer : IAsyncDisposable
{
    private readonly WebApplication _application;
    private readonly TaskCompletionSource _restartRequest;

    public Uri BaseUri { get; }

    /// <summary>
    /// Completes once the server was asked to restart.
    /// </summary>
    public Task RestartRequested => _restartRequest.Task;

    private IdentityServer(WebApplication application, TaskCompletionSource restartRequest, Uri baseUri)
    {
        _application = application;
        _restartRequest = restartRequest;
        BaseUri = baseUri;
    }

    /// <summary>
    /// Stop the server as the Api's program does: the requests in progress (the restart's answer among them) finish first.
    /// </summary>
    public Task StopAsync() =>
        _application.StopAsync(TestContext.Current.CancellationToken);

    public ValueTask DisposeAsync() =>
        _application.DisposeAsync();

    public static class Factory
    {
        /// <summary>
        /// A server that answers like the Api, on <paramref name="port"/>.
        /// </summary>
        public static Task<IdentityServer> StartApiAsync(int port) =>
            StartAsync(port, AppIdentity.Name, new AppBuild().Commit);

        /// <summary>
        /// A server that answers like the Api, but of another build, on <paramref name="port"/>.
        /// </summary>
        public static Task<IdentityServer> StartOtherBuildAsync(int port) =>
            StartAsync(port, AppIdentity.Name, "0000000000000000000000000000000000000000");

        /// <summary>
        /// A server that answers, but not like the Api, on <paramref name="port"/>.
        /// </summary>
        public static Task<IdentityServer> StartOtherProgramAsync(int port) =>
            StartAsync(port, "Some other program", null);

        private static async Task<IdentityServer> StartAsync(int port, string identity, string? buildCommit)
        {
            WebApplicationBuilder builder = WebApplication.CreateSlimBuilder();
            builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, port));
            builder.Logging.ClearProviders();

            WebApplication application = builder.Build();
            TaskCompletionSource restartRequest = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            application.MapGet(GetIdentityRequest.Route, () => identity);
            application.MapGet(GetVersionRequest.Route, () => new ApiVersion { BuildCommit = buildCommit });
            application.MapPost(RestartServerRequest.Route, AcceptRestart);
            try
            {
                await application.StartAsync(TestContext.Current.CancellationToken);
            }
            catch
            {
                // The port was taken, or the test was cancelled: nothing else will dispose it.
                await application.DisposeAsync();

                throw;
            }

            return new IdentityServer(application, restartRequest, new LocalPorts().UriOf(port));

            IResult AcceptRestart()
            {
                restartRequest.TrySetResult();

                return Results.Accepted();
            }
        }
    }
}
