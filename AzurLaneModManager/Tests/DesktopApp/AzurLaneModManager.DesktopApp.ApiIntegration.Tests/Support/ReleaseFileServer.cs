using System.Net;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Requests.Server;
using AzurLaneModManager.ApiContract.Requests.Versions;
using AzurLaneModManager.ApiContract.Updates;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Tests.Support;

/// <summary>
/// A web server on this PC that answers the routes of an update like the Api: the latest release, its zip, and the request to update itself.
/// </summary>
public sealed class ReleaseFileServer : IAsyncDisposable
{
    private readonly WebApplication _application;
    private int _updateRequestCount;

    public Uri BaseUri { get; }

    /// <summary>
    /// What the latest release's route answers.
    /// </summary>
    public LatestVersion Latest { get; set; } = new LatestVersion();

    /// <summary>
    /// The bytes the zip's route answers with.
    /// </summary>
    public byte[] Zip { get; set; } = [];

    /// <summary>
    /// The status the zip's route answers with; only <see cref="HttpStatusCode.OK"/> sends <see cref="Zip"/>.
    /// </summary>
    public HttpStatusCode ZipStatus { get; set; } = HttpStatusCode.OK;

    /// <summary>
    /// Whether the zip's route breaks the connection halfway through <see cref="Zip"/>.
    /// </summary>
    public bool CutsOffZip { get; set; }

    /// <summary>
    /// Whether the zip's route leaves out the length of <see cref="Zip"/>, so the client only finds its size by reading it.
    /// </summary>
    public bool OmitsZipLength { get; set; }

    /// <summary>
    /// When set, the zip's route waits for it halfway through <see cref="Zip"/>.
    /// </summary>
    public TaskCompletionSource? ZipBodyHold { get; set; }

    /// <summary>
    /// Completes when the zip's route has sent the first half of <see cref="Zip"/>.
    /// </summary>
    public TaskCompletionSource ZipHalfSent { get; } = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// The status the request to update itself answers with.
    /// </summary>
    public HttpStatusCode UpdateStatus { get; set; } = HttpStatusCode.Accepted;

    /// <summary>
    /// When set, the zip's route waits for it before it answers.
    /// </summary>
    public TaskCompletionSource? ZipHold { get; set; }

    /// <summary>
    /// Completes when the zip's route is asked for the zip; a test replaces it to wait for a later request.
    /// </summary>
    public TaskCompletionSource ZipRequested { get; set; } = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// How many times the server was asked to update itself.
    /// </summary>
    public int UpdateRequestCount => Volatile.Read(ref _updateRequestCount);

    private ReleaseFileServer(WebApplication application, Uri baseUri)
    {
        _application = application;
        BaseUri = baseUri;
    }

    public ValueTask DisposeAsync() =>
        _application.DisposeAsync();

    private async Task AnswerZipAsync(HttpContext context)
    {
        ZipRequested.TrySetResult();
        if (ZipHold is TaskCompletionSource hold)
            await hold.Task;

        context.Response.StatusCode = (int)ZipStatus;
        if (ZipStatus != HttpStatusCode.OK)
            return;

        if (!OmitsZipLength)
            context.Response.ContentLength = Zip.Length;

        int halfLength = Zip.Length / 2;
        await context.Response.Body.WriteAsync(Zip.AsMemory(0, halfLength));
        await context.Response.Body.FlushAsync();
        if (CutsOffZip)
        {
            context.Abort();
            return;
        }

        ZipHalfSent.TrySetResult();
        if (ZipBodyHold is TaskCompletionSource bodyHold)
            await bodyHold.Task;

        await context.Response.Body.WriteAsync(Zip.AsMemory(halfLength));
    }

    private IResult AnswerUpdate()
    {
        Interlocked.Increment(ref _updateRequestCount);

        return Results.StatusCode((int)UpdateStatus);
    }

    public static class Factory
    {
        public static async Task<ReleaseFileServer> StartAsync()
        {
            LocalPorts ports = new LocalPorts();
            int port = ports.FindFree();
            WebApplicationBuilder builder = WebApplication.CreateSlimBuilder();
            builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, port));
            builder.Logging.ClearProviders();

            WebApplication application = builder.Build();
            ReleaseFileServer server = new ReleaseFileServer(application, ports.UriOf(port));
            application.MapGet(GetLatestVersionRequest.Route, () => Results.Json(server.Latest, ApiJson.CreateOptions()));
            application.MapGet(GetReleaseFileRequest.Route, (RequestDelegate)server.AnswerZipAsync);
            application.MapPost(UpdateServerRequest.Route, server.AnswerUpdate);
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

            return server;
        }
    }
}
