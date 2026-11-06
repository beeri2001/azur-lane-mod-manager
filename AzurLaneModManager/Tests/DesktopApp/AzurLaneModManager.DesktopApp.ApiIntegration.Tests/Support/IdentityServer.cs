using System.Net;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Requests.Versions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Tests.Support;

/// <summary>
/// A web server on this PC that only answers the Api's identity request, with the Api's name or with another one (a program that is not the Api), and, like the
///  Api, which build it is: the tests' own, or another.
/// </summary>
public sealed class IdentityServer : IAsyncDisposable
{
    private readonly WebApplication _application;

    public Uri BaseUri { get; }

    private IdentityServer(WebApplication application, Uri baseUri)
    {
        _application = application;
        BaseUri = baseUri;
    }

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
            application.MapGet(GetIdentityRequest.Route, () => identity);
            application.MapGet(GetVersionRequest.Route, () => new ApiVersion { BuildCommit = buildCommit });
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

            return new IdentityServer(application, new LocalPorts().UriOf(port));
        }
    }
}
