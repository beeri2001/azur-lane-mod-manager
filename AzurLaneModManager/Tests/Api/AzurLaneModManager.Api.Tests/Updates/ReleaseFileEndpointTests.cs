using System.Net;
using System.Net.Http.Headers;
using System.Text;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.Api.Updates;
using AzurLaneModManager.ApiContract.Requests.Versions;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Api.Tests.Updates;

public sealed class ReleaseFileEndpointTests : IDisposable
{
    private const string ReleaseCommit = "1111111111111111111111111111111111111111";
    private const string ZipKind = ReleaseFileKinds.DesktopAndApiWindowsX64;
    private const string ZipName = "AzurLaneModManager-desktop-and-api-win-x64.zip";
    private static readonly byte[] ZipContent = Encoding.UTF8.GetBytes("the zip of the first release");

    private readonly FakeGitHub _gitHub = new FakeGitHub();
    private readonly FakeDownloads _downloads = new FakeDownloads();
    private readonly TemporaryDirectory _directory = new TemporaryDirectory();

    [Fact]
    public async Task AReadyFileIsServedWithItsDigestAsItsETag()
    {
        await using ApiTestHost host = await StartWithReleaseAsync();
        await DownloadAsync(host);

        using HttpResponseMessage response = await host.SendAsync(new GetReleaseFileRequest(ZipKind));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(ZipContent, await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken));
        Assert.Equal(ETag(FakeRelease.Sha256(ZipContent)), response.Headers.ETag);
        Assert.Equal(ZipName, response.Content.Headers.ContentDisposition?.FileName);
        Assert.Contains("bytes", response.Headers.AcceptRanges);
    }

    // A phone on a weak Wi-Fi resumes a download where it stopped.
    [Fact]
    public async Task ARangeOfTheFileIsServedForTheSameRelease()
    {
        await using ApiTestHost host = await StartWithReleaseAsync();
        await DownloadAsync(host);

        using HttpResponseMessage response = await SendResumedAsync(host, ETag(FakeRelease.Sha256(ZipContent)));

        Assert.Equal(HttpStatusCode.PartialContent, response.StatusCode);
        Assert.Equal(ZipContent[4..], await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken));
    }

    // A download that resumes after the release changed starts over, instead of joining two releases' files.
    [Fact]
    public async Task AResumedDownloadOfAnotherReleaseGetsTheWholeFile()
    {
        await using ApiTestHost host = await StartWithReleaseAsync();
        await DownloadAsync(host);

        using HttpResponseMessage response = await SendResumedAsync(host, ETag(new string('c', 64)));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(ZipContent, await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken));
    }

    // The app never waits for the mod server's download: it follows the file's state through the latest version.
    [Fact]
    public async Task AFileNotReadyIsAnsweredUnavailableAndDownloaded()
    {
        await using ApiTestHost host = await StartWithReleaseAsync();
        _downloads.HoldAnswers();

        using HttpResponseMessage notReady = await host.SendAsync(new GetReleaseFileRequest(ZipKind));
        ReleaseFileStatus status = await ApiTestHost.ReadJsonAsync<ReleaseFileStatus>(notReady);
        _downloads.ReleaseAnswers();
        await host.Services.GetRequiredService<ReleaseFileService>().DownloadAsync(ZipKind);
        using HttpResponseMessage ready = await host.SendAsync(new GetReleaseFileRequest(ZipKind));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, notReady.StatusCode);
        Assert.Equal((ReleaseFileState.Downloading, ZipContent.Length, FakeRelease.Sha256(ZipContent)), (status.State, status.Size, status.Sha256));
        Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
    }

    [Theory]
    [InlineData(ReleaseFileKinds.AndroidArm64AndX64)]
    [InlineData("api-linux-arm64")]
    public async Task AKindTheReleaseDoesNotHaveIsNotFound(string kind)
    {
        await using ApiTestHost host = await StartWithReleaseAsync();

        using HttpResponseMessage response = await host.SendAsync(new GetReleaseFileRequest(kind));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task WithoutAReleaseNoFileIsFound()
    {
        await using ApiTestHost host = await ApiTestHost.StartAsync(_directory.Path);

        using HttpResponseMessage response = await host.SendAsync(new GetReleaseFileRequest(ZipKind));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    public void Dispose() =>
        _directory.Dispose();

    private static EntityTagHeaderValue ETag(string sha256) =>
        new EntityTagHeaderValue($"\"{sha256}\"");

    // The Api's build is not compared with the release (the fake GitHub does not know it), so the file is downloaded only once it is asked for.
    private Task<ApiTestHost> StartWithReleaseAsync()
    {
        new FakeRelease(_gitHub, _downloads, UpdateSettings.DefaultRepository).Answer("v1.0", ReleaseCommit, (ZipKind, ZipName, ZipContent));

        return ApiTestHost.StartAsync(_directory.Path, ReplaceGitHub);
    }

    private void ReplaceGitHub(IServiceCollection services)
    {
        services.AddSingleton(new GitHubReleaseClient(new FakeHttpClientFactory(new HttpClient(_gitHub))));
        services.AddHttpClient(ReleaseFileDownloader.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => _downloads);
    }

    private static async Task DownloadAsync(ApiTestHost host)
    {
        using HttpResponseMessage response = await host.SendAsync(new GetReleaseFileRequest(ZipKind));
        await host.Services.GetRequiredService<ReleaseFileService>().DownloadAsync(ZipKind);
    }

    private static Task<HttpResponseMessage> SendResumedAsync(ApiTestHost host, EntityTagHeaderValue ifRange)
    {
        HttpRequestMessage request = new GetReleaseFileRequest(ZipKind).ToHttpRequest(host.Client.BaseAddress!);
        request.Headers.Range = new RangeHeaderValue(4, null);
        request.Headers.IfRange = new RangeConditionHeaderValue(ifRange);

        return host.Client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
