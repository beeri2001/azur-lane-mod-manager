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

    private static GameFileImportService CreateService(ApiTestHost host, FailedUploadFixture kept, string dataDirectory)
    {
        EventBus eventBus = new EventBus(null, exception => throw exception);
        GameFileImportClient client = new GameFileImportClient(new ApiRequestSender(new FakeHttpClientFactory(host.Client)));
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

    private static async Task<List<GameFileImportFile>> ListOnTheModServerAsync(ApiTestHost host)
    {
        using HttpResponseMessage response = await host.SendAsync(new GetGameFileImportRequest());

        return await ApiTestHost.ReadJsonAsync<List<GameFileImportFile>>(response);
    }
}
