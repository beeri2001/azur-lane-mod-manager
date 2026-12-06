using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.GameFileImport;
using AzurLaneModManager.ApiContract.Requests.GameFileImport;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.DesktopApp.ModUpload;
using AzurLaneModManager.DesktopApp.Tests.Support;
using AzurLaneModManager.Events;
using AzurLaneModManager.Progress;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.DesktopApp.GameFileImport.Tests;

/// <summary>
/// The import from Android on the desktop: downloading the files the phone sent to the real mod server, and what happens to them when the review ends.
/// </summary>
public sealed class GameFileImportServiceTests
{
    private const string PaintingPath = "AssetBundles/painting/test_1";
    private const string FacePath = "AssetBundles/paintingface/test_1";
    private const string OtherPaintingPath = "AssetBundles/painting/test_2";
    private static readonly byte[] PaintingContent = [1, 2, 3, 4];
    private static readonly byte[] FaceContent = [5, 6, 7];

    [Fact]
    public async Task DownloadsTheWaitingFilesAtTheirGamePathsAndGivesTheirAssetBundlesDirectory()
    {
        using TemporaryDirectory data = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(Path.Combine(data.Path, "api"));
        await using FailedUploadFixture kept = new FailedUploadFixture();
        GameFileImportService service = CreateService(host, kept, data.Path);
        await SendFromThePhoneAsync(host, PaintingPath, PaintingContent);
        await SendFromThePhoneAsync(host, FacePath, FaceContent);

        string importDirectory = await service.DownloadAsync(CreateApi(host), TestContext.Current.CancellationToken);

        Assert.Equal("AssetBundles", Path.GetFileName(importDirectory));
        Assert.Equal(PaintingContent, await File.ReadAllBytesAsync(Path.Combine(importDirectory, "painting", "test_1"), TestContext.Current.CancellationToken));
        Assert.Equal(FaceContent, await File.ReadAllBytesAsync(Path.Combine(importDirectory, "paintingface", "test_1"), TestContext.Current.CancellationToken));
        Assert.Equal(2, service.WaitingFiles.Count);
        Assert.StartsWith(DownloadsDirectory(data.Path), importDirectory, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task WhenTheReviewEndsTheFilesAreDeletedFromTheModServerAndTheCopyGoes()
    {
        using TemporaryDirectory data = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(Path.Combine(data.Path, "api"));
        await using FailedUploadFixture kept = new FailedUploadFixture();
        GameFileImportService service = CreateService(host, kept, data.Path);
        await SendFromThePhoneAsync(host, PaintingPath, PaintingContent);
        string importDirectory = await service.DownloadAsync(CreateApi(host), TestContext.Current.CancellationToken);

        await service.EndReviewAsync(CreateApi(host), importDirectory);

        Assert.Empty(await ListOnTheModServerAsync(host));
        Assert.Empty(service.WaitingFiles);
        Assert.Empty(Directory.GetDirectories(DownloadsDirectory(data.Path)));
    }

    // Files in a review, or in its upload, are not offered again until it ends (user, 2026-12-01); a file the phone sends meanwhile is.
    [Fact]
    public async Task FilesInAReviewAreNotWaitingButAFileSentMeanwhileIs()
    {
        using TemporaryDirectory data = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(Path.Combine(data.Path, "api"));
        await using FailedUploadFixture kept = new FailedUploadFixture();
        GameFileImportService service = CreateService(host, kept, data.Path);
        await SendFromThePhoneAsync(host, PaintingPath, PaintingContent);
        await service.DownloadAsync(CreateApi(host), TestContext.Current.CancellationToken);

        Assert.Empty(service.ImportableFiles);

        await SendFromThePhoneAsync(host, OtherPaintingPath, PaintingContent);
        await service.RefreshAsync(CreateApi(host), TestContext.Current.CancellationToken);

        GameFileImportFile waiting = Assert.Single(service.ImportableFiles);
        Assert.Equal(OtherPaintingPath, waiting.TargetPath);
    }

    [Fact]
    public async Task ADownloadDuringAReviewTakesOnlyTheFilesNotInIt()
    {
        using TemporaryDirectory data = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(Path.Combine(data.Path, "api"));
        await using FailedUploadFixture kept = new FailedUploadFixture();
        GameFileImportService service = CreateService(host, kept, data.Path);
        await SendFromThePhoneAsync(host, PaintingPath, PaintingContent);
        await service.DownloadAsync(CreateApi(host), TestContext.Current.CancellationToken);
        await SendFromThePhoneAsync(host, OtherPaintingPath, PaintingContent);

        string secondDirectory = await service.DownloadAsync(CreateApi(host), TestContext.Current.CancellationToken);

        Assert.Equal([OtherPaintingPath], ListDownloaded(secondDirectory));
    }

    [Fact]
    public async Task AfterACancelledReviewItsFilesAreWaitingAgain()
    {
        using TemporaryDirectory data = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(Path.Combine(data.Path, "api"));
        await using FailedUploadFixture kept = new FailedUploadFixture();
        GameFileImportService service = CreateService(host, kept, data.Path);
        await SendFromThePhoneAsync(host, PaintingPath, PaintingContent);
        string importDirectory = await service.DownloadAsync(CreateApi(host), TestContext.Current.CancellationToken);

        await service.CancelReviewAsync(importDirectory);

        Assert.Single(service.ImportableFiles);
    }

    // Cancelling the review is not discarding: the files stay waiting to be imported later (user, 2026-12-01); only the copy on this PC goes.
    [Fact]
    public async Task WhenTheReviewIsCancelledTheFilesStayWaitingAndTheCopyGoes()
    {
        using TemporaryDirectory data = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(Path.Combine(data.Path, "api"));
        await using FailedUploadFixture kept = new FailedUploadFixture();
        GameFileImportService service = CreateService(host, kept, data.Path);
        await SendFromThePhoneAsync(host, PaintingPath, PaintingContent);
        string importDirectory = await service.DownloadAsync(CreateApi(host), TestContext.Current.CancellationToken);

        await service.CancelReviewAsync(importDirectory);

        Assert.Single(await ListOnTheModServerAsync(host));
        Assert.Single(service.WaitingFiles);
        Assert.Empty(Directory.GetDirectories(DownloadsDirectory(data.Path)));
    }

    [Fact]
    public async Task AFileThePhoneSentAgainDuringTheReviewStaysWaiting()
    {
        using TemporaryDirectory data = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(Path.Combine(data.Path, "api"));
        await using FailedUploadFixture kept = new FailedUploadFixture();
        GameFileImportService service = CreateService(host, kept, data.Path);
        await SendFromThePhoneAsync(host, PaintingPath, PaintingContent);
        string importDirectory = await service.DownloadAsync(CreateApi(host), TestContext.Current.CancellationToken);
        await SendFromThePhoneAsync(host, PaintingPath, [9, 9, 9, 9, 9, 9]);

        await service.EndReviewAsync(CreateApi(host), importDirectory);

        GameFileImportFile waiting = Assert.Single(await ListOnTheModServerAsync(host));
        Assert.Equal(6, waiting.Length);
    }

    [Fact]
    public async Task TheEndOfAReviewOfAnotherDirectoryChangesNothing()
    {
        using TemporaryDirectory data = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(Path.Combine(data.Path, "api"));
        await using FailedUploadFixture kept = new FailedUploadFixture();
        GameFileImportService service = CreateService(host, kept, data.Path);
        await SendFromThePhoneAsync(host, PaintingPath, PaintingContent);
        await service.DownloadAsync(CreateApi(host), TestContext.Current.CancellationToken);

        await service.EndReviewAsync(CreateApi(host), Path.Combine(data.Path, "somewhere else"));

        Assert.Single(await ListOnTheModServerAsync(host));
        Assert.Single(Directory.GetDirectories(DownloadsDirectory(data.Path)));
    }

    [Fact]
    public async Task ACopyWhoseReviewNeverEndedGoesAtTheNextCleanUp()
    {
        using TemporaryDirectory data = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(Path.Combine(data.Path, "api"));
        await using FailedUploadFixture kept = new FailedUploadFixture();
        await SendFromThePhoneAsync(host, PaintingPath, PaintingContent);
        await CreateService(host, kept, data.Path).DownloadAsync(CreateApi(host), TestContext.Current.CancellationToken);

        // As after a restart: the service that downloaded it is gone, so no review shows the copy.
        await CreateService(host, kept, data.Path).DeleteUnusedCopiesAsync();

        Assert.Empty(Directory.GetDirectories(DownloadsDirectory(data.Path)));
        Assert.Single(await ListOnTheModServerAsync(host));
    }

    [Fact]
    public async Task ACopyWhoseReviewShowsIsKeptByTheCleanUp()
    {
        using TemporaryDirectory data = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(Path.Combine(data.Path, "api"));
        await using FailedUploadFixture kept = new FailedUploadFixture();
        GameFileImportService service = CreateService(host, kept, data.Path);
        await SendFromThePhoneAsync(host, PaintingPath, PaintingContent);
        await service.DownloadAsync(CreateApi(host), TestContext.Current.CancellationToken);

        await service.DeleteUnusedCopiesAsync();

        Assert.Single(Directory.GetDirectories(DownloadsDirectory(data.Path)));
    }

    [Fact]
    public async Task ACopyStillDownloadingIsKeptByTheCleanUp()
    {
        using TemporaryDirectory data = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(Path.Combine(data.Path, "api"));
        await using FailedUploadFixture kept = new FailedUploadFixture();
        SecondDownloadPausingHandler pausingHandler = new SecondDownloadPausingHandler();
        using HttpClient pausingClient = host.CreateClient(pausingHandler);
        GameFileImportService service = CreateService(pausingClient, kept, data.Path);
        await SendFromThePhoneAsync(host, PaintingPath, PaintingContent);
        await SendFromThePhoneAsync(host, FacePath, FaceContent);
        Task<string> download = service.DownloadAsync(CreateApi(host), TestContext.Current.CancellationToken);
        await pausingHandler.Paused.Task.WaitAsync(TestContext.Current.CancellationToken);

        // As when an upload ends meanwhile, which cleans up the copies.
        await service.DeleteUnusedCopiesAsync();
        pausingHandler.Release.SetResult();
        string importDirectory = await download;

        Assert.Equal(2, ListDownloaded(importDirectory).Count);
    }

    [Fact]
    public async Task DiscardingDeletesEveryWaitingFile()
    {
        using TemporaryDirectory data = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(Path.Combine(data.Path, "api"));
        await using FailedUploadFixture kept = new FailedUploadFixture();
        GameFileImportService service = CreateService(host, kept, data.Path);
        await SendFromThePhoneAsync(host, PaintingPath, PaintingContent);
        await SendFromThePhoneAsync(host, FacePath, FaceContent);

        await service.DiscardAsync(CreateApi(host));

        Assert.Empty(await ListOnTheModServerAsync(host));
        Assert.Empty(service.WaitingFiles);
    }

    // The game's own layout files, which the phone sends with modded layers for the previews (user, 2026-12-01): beside the AssetBundles directory that is imported,
    //  so they are never part of a mod.
    [Fact]
    public async Task DownloadsTheReferenceFilesBesideTheImportedDirectory()
    {
        using TemporaryDirectory data = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(Path.Combine(data.Path, "api"));
        await using FailedUploadFixture kept = new FailedUploadFixture();
        GameFileImportService service = CreateService(host, kept, data.Path);
        await SendFromThePhoneAsync(host, PaintingPath, PaintingContent);
        await SendReferenceFromThePhoneAsync(host, PaintingPath, FaceContent);

        string importDirectory = await service.DownloadAsync(CreateApi(host), TestContext.Current.CancellationToken);

        Assert.Equal([PaintingPath], ListDownloaded(importDirectory));
        string? referenceDirectory = service.FindReferenceDirectory(importDirectory);
        Assert.NotNull(referenceDirectory);
        Assert.False(referenceDirectory.StartsWith(importDirectory, StringComparison.OrdinalIgnoreCase));
        Assert.Equal(FaceContent, await File.ReadAllBytesAsync(Path.Combine(referenceDirectory, "AssetBundles", "painting", "test_1"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ReferenceFilesAreNotWaitingToBeImported()
    {
        using TemporaryDirectory data = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(Path.Combine(data.Path, "api"));
        await using FailedUploadFixture kept = new FailedUploadFixture();
        GameFileImportService service = CreateService(host, kept, data.Path);
        await SendReferenceFromThePhoneAsync(host, PaintingPath, FaceContent);

        await service.RefreshAsync(CreateApi(host), TestContext.Current.CancellationToken);

        Assert.Empty(service.WaitingFiles);
        Assert.Empty(service.ImportableFiles);

        await SendFromThePhoneAsync(host, OtherPaintingPath, PaintingContent);
        await service.RefreshAsync(CreateApi(host), TestContext.Current.CancellationToken);

        GameFileImportFile waiting = Assert.Single(service.ImportableFiles);
        Assert.Equal(OtherPaintingPath, waiting.TargetPath);
        Assert.Single(service.WaitingFiles);
    }

    [Fact]
    public async Task WhenTheReviewEndsTheReferenceFilesAreDeletedWithTheFiles()
    {
        using TemporaryDirectory data = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(Path.Combine(data.Path, "api"));
        await using FailedUploadFixture kept = new FailedUploadFixture();
        GameFileImportService service = CreateService(host, kept, data.Path);
        await SendFromThePhoneAsync(host, PaintingPath, PaintingContent);
        await SendReferenceFromThePhoneAsync(host, PaintingPath, FaceContent);
        string importDirectory = await service.DownloadAsync(CreateApi(host), TestContext.Current.CancellationToken);

        await service.EndReviewAsync(CreateApi(host), importDirectory);

        Assert.Empty(await ListOnTheModServerAsync(host));
        Assert.Null(service.FindReferenceDirectory(importDirectory));
    }

    [Fact]
    public async Task DiscardingDeletesTheReferenceFilesToo()
    {
        using TemporaryDirectory data = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(Path.Combine(data.Path, "api"));
        await using FailedUploadFixture kept = new FailedUploadFixture();
        GameFileImportService service = CreateService(host, kept, data.Path);
        await SendFromThePhoneAsync(host, PaintingPath, PaintingContent);
        await SendReferenceFromThePhoneAsync(host, PaintingPath, FaceContent);

        await service.DiscardAsync(CreateApi(host));

        Assert.Empty(await ListOnTheModServerAsync(host));
    }

    [Fact]
    public async Task ADirectoryThatIsNoDownloadHasNoReferenceFiles()
    {
        using TemporaryDirectory data = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(Path.Combine(data.Path, "api"));
        await using FailedUploadFixture kept = new FailedUploadFixture();
        GameFileImportService service = CreateService(host, kept, data.Path);

        Assert.Null(service.FindReferenceDirectory(Path.Combine(data.Path, "somewhere else")));
    }

    private static GameFileImportService CreateService(ApiTestHost host, FailedUploadFixture kept, string dataDirectory) =>
        CreateService(host.Client, kept, dataDirectory);

    private static GameFileImportService CreateService(HttpClient httpClient, FailedUploadFixture kept, string dataDirectory)
    {
        EventBus eventBus = new EventBus(null, exception => throw exception);
        GameFileImportClient client = new GameFileImportClient(new ApiRequestSender(new FakeHttpClientFactory(httpClient)));
        FailedUploadService failedUploads = new FailedUploadService(kept.CreateStore(), eventBus);

        return new GameFileImportService(client, failedUploads, new ProgressService(eventBus), eventBus, DownloadsDirectory(dataDirectory));
    }

    private static string DownloadsDirectory(string dataDirectory) =>
        Path.Combine(dataDirectory, "downloads");

    private static DiscoveredApi CreateApi(ApiTestHost host) =>
        new DiscoveredApi("Test Api", host.Client.BaseAddress!);

    private static async Task SendFromThePhoneAsync(ApiTestHost host, string targetPath, byte[] content)
    {
        using HttpResponseMessage response = await host.SendAsync(new UploadGameFileImportFileRequest(targetPath, new MemoryStream(content)));
        response.EnsureSuccessStatusCode();
    }

    private static async Task SendReferenceFromThePhoneAsync(ApiTestHost host, string targetPath, byte[] content)
    {
        using HttpResponseMessage response = await host.SendAsync(new UploadGameFileImportReferenceRequest(targetPath, new MemoryStream(content)));
        response.EnsureSuccessStatusCode();
    }

    private static async Task<List<GameFileImportFile>> ListOnTheModServerAsync(ApiTestHost host)
    {
        using HttpResponseMessage response = await host.SendAsync(new GetGameFileImportRequest());

        return await ApiTestHost.ReadJsonAsync<List<GameFileImportFile>>(response);
    }

    // The game paths of the files a download wrote into its AssetBundles directory.
    private static List<string> ListDownloaded(string importDirectory)
    {
        IEnumerable<string> pathQuery =
            from path in Directory.EnumerateFiles(importDirectory, "*", SearchOption.AllDirectories)
            select "AssetBundles/" + Path.GetRelativePath(importDirectory, path).Replace('\\', '/');

        return pathQuery.ToList();
    }

    // Holds back the download of the second file until Release, and says when it does (Paused).
    private sealed class SecondDownloadPausingHandler : DelegatingHandler
    {
        private int _downloadCount;

        public TaskCompletionSource Paused { get; } = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource Release { get; } = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            bool isDownload = request.Method == HttpMethod.Get && request.RequestUri!.AbsolutePath.StartsWith("/game-file-import/files/", StringComparison.Ordinal);
            if (isDownload && Interlocked.Increment(ref _downloadCount) == 2)
            {
                Paused.SetResult();
                await Release.Task.WaitAsync(cancellationToken);
            }

            return await base.SendAsync(request, cancellationToken);
        }
    }
}
