using System.Net;
using System.Text;
using AzurLaneModManager.Api.Server;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.Api.Tests.Updates;
using AzurLaneModManager.Api.Updates;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Requests.Server;
using AzurLaneModManager.ApiContract.Requests.Versions;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Api.Tests.Server;

// Through ApiTestHost: the Api's own program only follows an update request when its start script started it, so a request that is accepted leaves the test's Api running.
public sealed class ServerUpdateTests : IDisposable
{
    private const string ReleaseCommit = "1111111111111111111111111111111111111111";
    private const string ZipKind = ReleaseFileKinds.DesktopAndApiWindowsX64;
    private const string ZipName = "AzurLaneModManager-desktop-and-api-win-x64.zip";
    private static readonly byte[] ZipContent = Encoding.UTF8.GetBytes("the zip of a newer release");
    private static readonly string[] EveryApiKind = [ReleaseFileKinds.DesktopAndApiWindowsX64, ReleaseFileKinds.ApiLinuxArm64, ReleaseFileKinds.ApiLinuxX64];

    private readonly FakeGitHub _gitHub = new FakeGitHub();
    private readonly FakeDownloads _downloads = new FakeDownloads();
    private readonly TemporaryDirectory _directory = new TemporaryDirectory();
    private readonly AppBuild _appBuild = new AppBuild();

    // A build from the source code, and the Api on Linux without its start script.
    [Fact]
    public async Task AModServerThatCannotUpdateItselfAnswersNotImplemented()
    {
        await using ApiTestHost host = await StartWithReleaseAsync(canUpdateItself: false);
        await DownloadZipAsync(host, "ahead");

        using HttpResponseMessage response = await host.SendAsync(new UpdateServerRequest());

        Assert.Equal(HttpStatusCode.NotImplemented, response.StatusCode);
        Assert.False(host.Services.GetRequiredService<ServerUpdateService>().Requested.IsCompleted);
    }

    [Fact]
    public async Task WithTheNewerReleasesZipReadyTheUpdateIsAcceptedAndAskedOfTheProgram()
    {
        await using ApiTestHost host = await StartWithReleaseAsync(canUpdateItself: true);
        await DownloadZipAsync(host, "ahead");

        using HttpResponseMessage response = await host.SendAsync(new UpdateServerRequest());
        ReadyReleaseFile zip = await host.Services.GetRequiredService<ServerUpdateService>().Requested.WaitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal(FakeRelease.Sha256(ZipContent), zip.File.Sha256);
        Assert.Equal(ZipContent, await File.ReadAllBytesAsync(zip.Path, TestContext.Current.CancellationToken));
    }

    // The mod server is already the release's version, or newer: there is nothing to update to.
    [Theory]
    [InlineData("identical")]
    [InlineData("behind")]
    public async Task AReleaseThatIsNotNewerIsAConflict(string comparison)
    {
        await using ApiTestHost host = await StartWithReleaseAsync(canUpdateItself: true);
        await DownloadZipAsync(host, comparison);

        using HttpResponseMessage response = await host.SendAsync(new UpdateServerRequest());

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.False(host.Services.GetRequiredService<ServerUpdateService>().Requested.IsCompleted);
    }

    // The app asks for the update only once the zip is ready; one that is still downloading is not waited for.
    [Fact]
    public async Task AZipThatIsNotReadyIsAConflict()
    {
        await using ApiTestHost host = await StartWithReleaseAsync(canUpdateItself: true);
        AnswerComparison("ahead");
        _downloads.HoldAnswers();

        using HttpResponseMessage response = await host.SendAsync(new UpdateServerRequest());
        bool requested = host.Services.GetRequiredService<ServerUpdateService>().Requested.IsCompleted;
        // The download the request started ends before the Api is released, so it does not log to a released logger.
        _downloads.ReleaseAnswers();
        await host.Services.GetRequiredService<ReleaseFileService>().DownloadAsync(ZipKind);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.False(requested);
    }

    // The release holds a file for each system; the program the server runs in says which one it unpacks.
    [Theory]
    [InlineData(ReleaseFileKinds.DesktopAndApiWindowsX64)]
    [InlineData(ReleaseFileKinds.ApiLinuxArm64)]
    [InlineData(ReleaseFileKinds.ApiLinuxX64)]
    public async Task TheUpdateUsesTheFileOfTheProgramsOwnKind(string updateFileKind)
    {
        await using ApiTestHost host = await StartWithEveryFileAsync(updateFileKind, downloadsReleaseFiles: true);
        AnswerComparison("ahead");
        await host.Services.GetRequiredService<LatestVersionService>().GetAsync(null, TestContext.Current.CancellationToken);
        foreach (string kind in EveryApiKind)
            await host.Services.GetRequiredService<ReleaseFileService>().DownloadAsync(kind);

        using HttpResponseMessage response = await host.SendAsync(new UpdateServerRequest());
        ReadyReleaseFile file = await host.Services.GetRequiredService<ServerUpdateService>().Requested.WaitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal(ContentOf(updateFileKind), await File.ReadAllBytesAsync(file.Path, TestContext.Current.CancellationToken));
    }

    // No app asks a mod server for a Linux file, so without this a mod server that does not download by itself could never update.
    [Theory]
    [InlineData(ReleaseFileKinds.DesktopAndApiWindowsX64)]
    [InlineData(ReleaseFileKinds.ApiLinuxArm64)]
    public async Task AskingForAnUpdateThatIsNotDownloadedStartsOnlyItsOwnDownload(string updateFileKind)
    {
        await using ApiTestHost host = await StartWithEveryFileAsync(updateFileKind, downloadsReleaseFiles: false);
        AnswerComparison("ahead");
        _downloads.HoldAnswers();

        using HttpResponseMessage response = await host.SendAsync(new UpdateServerRequest());
        ReleaseFileService files = host.Services.GetRequiredService<ReleaseFileService>();
        IEnumerable<string> downloadingQuery =
            from status in files.GetStatuses()
            where status.Value.State == ReleaseFileState.Downloading
            select status.Key;

        List<string> downloadingKinds = downloadingQuery.ToList();
        // The download the request started ends before the Api is released, so it does not log to a released logger.
        _downloads.ReleaseAnswers();
        await files.DownloadAsync(updateFileKind);
        using HttpResponseMessage laterResponse = await host.SendAsync(new UpdateServerRequest());

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal([updateFileKind], downloadingKinds);
        Assert.Equal(HttpStatusCode.Accepted, laterResponse.StatusCode);
    }

    [Theory]
    [InlineData("identical")]
    [InlineData("behind")]
    public async Task AskingForAnUpdateToAReleaseThatIsNotNewerStartsNoDownload(string comparison)
    {
        await using ApiTestHost host = await StartWithEveryFileAsync(ReleaseFileKinds.ApiLinuxArm64, downloadsReleaseFiles: false);
        AnswerComparison(comparison);

        using HttpResponseMessage response = await host.SendAsync(new UpdateServerRequest());
        IReadOnlyDictionary<string, ReleaseFileStatus> statuses = host.Services.GetRequiredService<ReleaseFileService>().GetStatuses();

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(EveryApiKind.Length, statuses.Count);
        Assert.All(statuses.Values, status => Assert.Equal(ReleaseFileState.NotDownloaded, status.State));
    }

    [Fact]
    public async Task WithoutAReleaseTheUpdateIsAConflict()
    {
        await using ApiTestHost host = await ApiTestHost.StartAsync(_directory.Path, services => ReplaceServices(services, canUpdateItself: true));

        using HttpResponseMessage response = await host.SendAsync(new UpdateServerRequest());

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    // The tray program's "Update" item follows the same rules as the route.
    [Fact]
    public async Task TheNewerReleasesReadyZipIsFound()
    {
        await using ApiTestHost host = await StartWithReleaseAsync(canUpdateItself: true);
        await DownloadZipAsync(host, "ahead");

        ReadyReleaseFile? zip = await host.Services.GetRequiredService<ServerUpdateFinder>().FindAsync(TestContext.Current.CancellationToken);

        Assert.NotNull(zip);
        Assert.Equal(FakeRelease.Sha256(ZipContent), zip.File.Sha256);
    }

    [Theory]
    [InlineData("identical")]
    [InlineData("behind")]
    public async Task NoUpdateIsFoundForAReleaseThatIsNotNewer(string comparison)
    {
        await using ApiTestHost host = await StartWithReleaseAsync(canUpdateItself: true);
        await DownloadZipAsync(host, comparison);

        ReadyReleaseFile? zip = await host.Services.GetRequiredService<ServerUpdateFinder>().FindAsync(TestContext.Current.CancellationToken);

        Assert.Null(zip);
    }

    [Fact]
    public async Task NoUpdateIsFoundWhileTheZipIsNotReady()
    {
        await using ApiTestHost host = await StartWithReleaseAsync(canUpdateItself: true);
        AnswerComparison("ahead");
        _downloads.HoldAnswers();

        ReadyReleaseFile? zip = await host.Services.GetRequiredService<ServerUpdateFinder>().FindAsync(TestContext.Current.CancellationToken);
        // The download the lookup started ends before the Api is released, so it does not log to a released logger.
        _downloads.ReleaseAnswers();
        await host.Services.GetRequiredService<ReleaseFileService>().DownloadAsync(ZipKind);

        Assert.Null(zip);
    }

    // The tray program unpacks the zip while the server runs on; the update is started only once, however often it is asked for.
    [Fact]
    public async Task TheFirstRequestCounts()
    {
        using ServerUpdateService service = new ServerUpdateService();
        ReadyReleaseFile first = CreateReadyFile("first");

        service.Request(first);
        service.Request(CreateReadyFile("second"));

        Assert.Same(first, await service.Requested);
    }

    // An update whose unpacking failed leaves the server running, and a later request tries again.
    [Fact]
    public async Task AfterAnUpdateThatCouldNotStartALaterRequestIsFollowed()
    {
        using ServerUpdateService service = new ServerUpdateService();
        ReadyReleaseFile second = CreateReadyFile("second");
        service.Request(CreateReadyFile("first"));

        service.AllowAnotherRequest();
        bool waitsAgain = !service.Requested.IsCompleted;
        service.Request(second);

        Assert.True(waitsAgain);
        Assert.Same(second, await service.Requested);
    }

    // Allowing another request while none came changes nothing: the program keeps waiting for the first.
    [Fact]
    public async Task AllowingAnotherRequestBeforeOneCameKeepsTheWait()
    {
        using ServerUpdateService service = new ServerUpdateService();
        Task<ReadyReleaseFile> requested = service.Requested;
        ReadyReleaseFile zip = CreateReadyFile("first");

        service.AllowAnotherRequest();
        service.Request(zip);

        Assert.Same(zip, await requested);
    }

    // A program waiting for a request to a server it has released is not left waiting.
    [Fact]
    public async Task ReleasingTheServiceWithoutARequestCancelsTheWait()
    {
        ServerUpdateService service = new ServerUpdateService();
        Task<ReadyReleaseFile> requested = service.Requested;

        service.Dispose();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => requested);
    }

    // An update that failed just as the server was released (restarted from the tray menu): the program does not wait again for a server it no longer runs.
    [Fact]
    public async Task AllowingAnotherRequestAfterTheServiceIsReleasedKeepsTheWaitCancelled()
    {
        ServerUpdateService service = new ServerUpdateService();
        service.Request(CreateReadyFile("first"));
        service.Dispose();

        service.AllowAnotherRequest();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.Requested);
    }

    public void Dispose() =>
        _directory.Dispose();

    private static ReadyReleaseFile CreateReadyFile(string name) =>
        new ReadyReleaseFile(name, new GitHubReleaseFile($"{name}.zip", 1, new Uri($"https://github.com/owner/suite/releases/download/v1.0/{name}.zip"), new string('a', 64)));

    private Task<ApiTestHost> StartWithReleaseAsync(bool canUpdateItself)
    {
        new FakeRelease(_gitHub, _downloads, UpdateSettings.DefaultRepository).Answer("v1.0", ReleaseCommit, (ZipKind, ZipName, ZipContent));

        return ApiTestHost.StartAsync(_directory.Path, services => ReplaceServices(services, canUpdateItself));
    }

    // A release with the mod server for every system, each file with its own content.
    private Task<ApiTestHost> StartWithEveryFileAsync(string updateFileKind, bool downloadsReleaseFiles)
    {
        (string Kind, string Name, byte[] Content)[] files = EveryApiKind.Select(kind => (kind, $"{kind}.file", ContentOf(kind))).ToArray();
        new FakeRelease(_gitHub, _downloads, UpdateSettings.DefaultRepository).Answer("v1.0", ReleaseCommit, files);

        return ApiTestHost.StartAsync(_directory.Path, services =>
        {
            ReplaceServices(services, canUpdateItself: true);
            services.AddSingleton(new ServerHost(updateFileKind));
            services.AddSingleton(new UpdateSettings(UpdateSettings.DefaultRepository, TimeSpan.FromHours(6), TimeSpan.FromMinutes(15), downloadsReleaseFiles: downloadsReleaseFiles));
        });
    }

    private static byte[] ContentOf(string kind) =>
        Encoding.UTF8.GetBytes($"the {kind} file of a newer release");

    private void ReplaceServices(IServiceCollection services, bool canUpdateItself)
    {
        services.AddSingleton(new GitHubReleaseClient(new FakeHttpClientFactory(new HttpClient(_gitHub))));
        services.AddHttpClient(ReleaseFileDownloader.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => _downloads);
        services.AddSingleton(new ServerHost(canUpdateItself ? ZipKind : null));
    }

    // How GitHub compares the mod server's own build with the release: "ahead" when the release is newer.
    private void AnswerComparison(string comparison) =>
        _gitHub.Answer($"repos/{UpdateSettings.DefaultRepository}/compare/{_appBuild.Commit}...{ReleaseCommit}", HttpStatusCode.OK, $$"""{"status":"{{comparison}}"}""");

    private async Task DownloadZipAsync(ApiTestHost host, string comparison)
    {
        AnswerComparison(comparison);
        using HttpResponseMessage response = await host.SendAsync(new GetReleaseFileRequest(ZipKind));
        await host.Services.GetRequiredService<ReleaseFileService>().DownloadAsync(ZipKind);
    }
}
