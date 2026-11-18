using System.Net;
using System.Security.Cryptography;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Requests.Versions;
using AzurLaneModManager.ApiContract.Updates;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Net.Http.Headers;

namespace AzurLaneModManager.MobileApp.Updating.Tests.Support;

/// <summary>
/// A web server on this PC that answers the routes of an update like the Api: the latest release and its APK, with the digest as the ETag and with ranges.
/// </summary>
public sealed class ApkFileServer : IAsyncDisposable
{
    private const string BinaryContentType = "application/octet-stream";

    private readonly WebApplication _application;
    private int _apkRequestCount;

    public Uri BaseUri { get; private set; } = new Uri("http://127.0.0.1/");

    /// <summary>
    /// What the latest release's route answers.
    /// </summary>
    public LatestVersion Latest { get; set; } = new LatestVersion();

    /// <summary>
    /// The bytes the APK's route answers with.
    /// </summary>
    public byte[] Apk { get; set; } = [];

    /// <summary>
    /// The status the APK's route answers with; only <see cref="HttpStatusCode.OK"/> sends <see cref="Apk"/>.
    /// </summary>
    public HttpStatusCode ApkStatus { get; set; } = HttpStatusCode.OK;

    /// <summary>
    /// Whether the APK's route breaks the connection halfway through <see cref="Apk"/>.
    /// </summary>
    public bool CutsOffApk { get; set; }

    /// <summary>
    /// Whether the APK's route answers a range request with the whole file.
    /// </summary>
    public bool IgnoresRanges { get; set; }

    /// <summary>
    /// When set, the APK's route waits for it before it answers.
    /// </summary>
    public TaskCompletionSource? ApkHold { get; set; }

    /// <summary>
    /// Completes when the APK's route is asked for the APK.
    /// </summary>
    public TaskCompletionSource ApkRequested { get; } = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// The Range header of the last request for the APK; empty when it asked for the whole file.
    /// </summary>
    public string LastRange { get; private set; } = "";

    /// <summary>
    /// How many times the APK was asked for.
    /// </summary>
    public int ApkRequestCount => Volatile.Read(ref _apkRequestCount);

    private ApkFileServer(WebApplication application)
    {
        _application = application;
    }

    public ValueTask DisposeAsync() =>
        _application.DisposeAsync();

    private async Task AnswerApkAsync(HttpContext context)
    {
        Interlocked.Increment(ref _apkRequestCount);
        LastRange = context.Request.Headers.Range.ToString();
        ApkRequested.TrySetResult();
        if (ApkHold is TaskCompletionSource hold)
            await hold.Task;

        if (ApkStatus != HttpStatusCode.OK)
        {
            context.Response.StatusCode = (int)ApkStatus;
            return;
        }

        if (CutsOffApk)
        {
            context.Response.ContentLength = Apk.Length;
            await context.Response.Body.WriteAsync(Apk.AsMemory(0, Apk.Length / 2));
            await context.Response.Body.FlushAsync();
            context.Abort();
            return;
        }

        EntityTagHeaderValue entityTag = new EntityTagHeaderValue($"\"{Convert.ToHexStringLower(SHA256.HashData(Apk))}\"");
        await Results.File(Apk, BinaryContentType, entityTag: entityTag, enableRangeProcessing: !IgnoresRanges).ExecuteAsync(context);
    }

    public static class Factory
    {
        public static async Task<ApkFileServer> StartAsync()
        {
            WebApplicationBuilder builder = WebApplication.CreateSlimBuilder();
            builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 0));
            builder.Logging.ClearProviders();

            WebApplication application = builder.Build();
            ApkFileServer server = new ApkFileServer(application);
            application.MapGet(GetLatestVersionRequest.Route, () => Results.Json(server.Latest, ApiJson.CreateOptions()));
            application.MapGet(GetReleaseFileRequest.Route, (RequestDelegate)server.AnswerApkAsync);
            try
            {
                await application.StartAsync(TestContext.Current.CancellationToken);
            }
            catch
            {
                // The test was cancelled: nothing else will dispose it.
                await application.DisposeAsync();

                throw;
            }

            server.BaseUri = new Uri(application.Urls.First());

            return server;
        }
    }
}
