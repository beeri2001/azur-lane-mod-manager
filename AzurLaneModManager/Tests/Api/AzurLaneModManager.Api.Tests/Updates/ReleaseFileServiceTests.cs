using System.Text;
using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.Api.Updates;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;

namespace AzurLaneModManager.Api.Tests.Updates;

public sealed class ReleaseFileServiceTests : IDisposable
{
    private const string Kind = ReleaseFileKinds.DesktopAndApiWindowsX64;
    private const string ZipName = "AzurLaneModManager-desktop-and-api-win-x64.zip";
    private static readonly byte[] ZipContent = Encoding.UTF8.GetBytes("the zip of the first release");
    private static readonly byte[] NewerZipContent = Encoding.UTF8.GetBytes("the zip of the newer release");

    private readonly FakeDownloads _downloads = new FakeDownloads();
    private readonly TemporaryDirectory _directory = new TemporaryDirectory();

    private string FilesDirectory => Path.Combine(_directory.Path, "Updates", "Files");

    [Fact]
    public async Task AFileThatMatchesItsDigestIsReady()
    {
        ReleaseFileService service = CreateService();
        service.OfferFiles(Files("v1.0", ZipContent));

        await service.DownloadAsync(Kind);

        ReleaseFileStatus status = Assert.Single(service.GetStatuses()).Value;
        Assert.Equal((ReleaseFileState.Ready, ZipContent.Length, FakeRelease.Sha256(ZipContent)), (status.State, status.Size, status.Sha256));
        ReadyReleaseFile? ready = service.FindReadyFile(Kind);
        Assert.NotNull(ready);
        Assert.Equal(ZipContent, await File.ReadAllBytesAsync(ready.Path, TestContext.Current.CancellationToken));
        Assert.Equal(ZipName, ready.File.Name);
    }

    [Fact]
    public void AFileNotDownloadedYetIsNotReady()
    {
        ReleaseFileService service = CreateService();
        service.OfferFiles(Files("v1.0", ZipContent));

        Assert.Equal(ReleaseFileState.NotDownloaded, Assert.Single(service.GetStatuses()).Value.State);
        Assert.Null(service.FindReadyFile(Kind));
        Assert.Equal(0, _downloads.RequestCount(DownloadPath("v1.0")));
    }

    // A file that is not the one the release lists is never served, and leaves nothing behind.
    [Fact]
    public async Task AFileThatDoesNotMatchItsDigestIsDeleted()
    {
        ReleaseFileService service = CreateService();
        service.OfferFiles(Files("v1.0", ZipContent));
        _downloads.Serve(DownloadPath("v1.0"), Encoding.UTF8.GetBytes("the zip of the first releasX"));

        await service.DownloadAsync(Kind);

        Assert.Equal(ReleaseFileState.DownloadFailed, Assert.Single(service.GetStatuses()).Value.State);
        Assert.Null(service.FindReadyFile(Kind));
        Assert.Empty(Directory.GetFiles(FilesDirectory));
    }

    // Reading stops at the listed size, so a host that sends more cannot fill the disk.
    [Fact]
    public async Task AFileLargerThanTheListSaysIsRefused()
    {
        ReleaseFileService service = CreateService();
        service.OfferFiles(Files("v1.0", ZipContent));
        _downloads.Serve(DownloadPath("v1.0"), [.. ZipContent, .. ZipContent]);

        await service.DownloadAsync(Kind);

        Assert.Equal(ReleaseFileState.DownloadFailed, Assert.Single(service.GetStatuses()).Value.State);
        Assert.Empty(Directory.GetFiles(FilesDirectory));
    }

    [Fact]
    public async Task AFileGitHubDoesNotHaveFails()
    {
        ReleaseFileService service = CreateService();
        service.OfferFiles(Files("v1.0", ZipContent, serve: false));

        await service.DownloadAsync(Kind);

        Assert.Equal(ReleaseFileState.DownloadFailed, Assert.Single(service.GetStatuses()).Value.State);
    }

    // A download that receives nothing more gives up, instead of a time limit for the whole file that a slow connection would never meet.
    [Fact]
    public async Task ADownloadThatStallsFails()
    {
        ReleaseFileService service = CreateService(stallTimeout: TimeSpan.FromMilliseconds(200));
        service.OfferFiles(Files("v1.0", ZipContent));
        _downloads.Stall(DownloadPath("v1.0"));

        await service.DownloadAsync(Kind);

        Assert.Equal(ReleaseFileState.DownloadFailed, Assert.Single(service.GetStatuses()).Value.State);
        Assert.Empty(Directory.GetFiles(FilesDirectory));
    }

    [Fact]
    public async Task AFailedDownloadIsTriedAgainWhenAsked()
    {
        ReleaseFileService service = CreateService();
        service.OfferFiles(Files("v1.0", ZipContent, serve: false));

        await service.DownloadAsync(Kind);
        _downloads.Serve(DownloadPath("v1.0"), ZipContent);
        await service.DownloadAsync(Kind);

        Assert.Equal(ReleaseFileState.Ready, Assert.Single(service.GetStatuses()).Value.State);
    }

    // Only a file not downloaded yet is started on its own; one that failed waits until it is asked for, or until GitHub gives the release again.
    [Fact]
    public async Task StartingTheMissingDownloadsLeavesAFailedOneAlone()
    {
        ReleaseFileService service = CreateService();
        service.OfferFiles(Files("v1.0", ZipContent, serve: false));

        await service.DownloadAsync(Kind);
        service.StartMissingDownloads();
        bool startedAgain = Assert.Single(service.GetStatuses()).Value.State == ReleaseFileState.Downloading;
        service.OfferFiles(Files("v1.0", ZipContent, serve: false));

        Assert.False(startedAgain);
        Assert.Equal(1, _downloads.RequestCount(DownloadPath("v1.0")));
        Assert.Equal(ReleaseFileState.NotDownloaded, Assert.Single(service.GetStatuses()).Value.State);
    }

    [Fact]
    public async Task AFileIsDownloadedOnceWhileItIsDownloading()
    {
        ReleaseFileService service = CreateService();
        service.OfferFiles(Files("v1.0", ZipContent));
        _downloads.HoldAnswers();

        Task first = service.DownloadAsync(Kind);
        service.StartMissingDownloads();
        Task second = service.DownloadAsync(Kind);
        ReleaseFileState whileHeld = Assert.Single(service.GetStatuses()).Value.State;
        _downloads.ReleaseAnswers();
        await Task.WhenAll(first, second);

        Assert.Equal(ReleaseFileState.Downloading, whileHeld);
        Assert.Equal(1, _downloads.RequestCount(DownloadPath("v1.0")));
        Assert.Equal(ReleaseFileState.Ready, Assert.Single(service.GetStatuses()).Value.State);
    }

    [Fact]
    public async Task StartingTheMissingDownloadsDownloadsThem()
    {
        ReleaseFileService service = CreateService();
        service.OfferFiles(Files("v1.0", ZipContent));

        service.StartMissingDownloads();
        ReleaseFileState started = Assert.Single(service.GetStatuses()).Value.State;
        await service.DownloadAsync(Kind);

        Assert.Equal(ReleaseFileState.Downloading, started);
        Assert.Equal(1, _downloads.RequestCount(DownloadPath("v1.0")));
        Assert.Equal(ReleaseFileState.Ready, Assert.Single(service.GetStatuses()).Value.State);
    }

    [Fact]
    public async Task AFileDownloadedBeforeIsReadyAfterARestart()
    {
        ReleaseFileService first = CreateService();
        first.OfferFiles(Files("v1.0", ZipContent));
        await first.DownloadAsync(Kind);

        ReleaseFileService afterRestart = CreateService();
        afterRestart.OfferFiles(Files("v1.0", ZipContent));

        Assert.Equal(ReleaseFileState.Ready, Assert.Single(afterRestart.GetStatuses()).Value.State);
        Assert.NotNull(afterRestart.FindReadyFile(Kind));
        Assert.Equal(1, _downloads.RequestCount(DownloadPath("v1.0")));
    }

    // A power cut can leave a file of the right size whose content never reached the disk.
    [Fact]
    public async Task AFileDamagedBeforeARestartIsDownloadedAgain()
    {
        ReleaseFileService first = CreateService();
        first.OfferFiles(Files("v1.0", ZipContent));
        await first.DownloadAsync(Kind);
        string keptPath = Assert.Single(Directory.GetFiles(FilesDirectory));
        File.WriteAllBytes(keptPath, new byte[ZipContent.Length]);

        ReleaseFileService afterRestart = CreateService();
        afterRestart.OfferFiles(Files("v1.0", ZipContent));

        Assert.Equal(ReleaseFileState.NotDownloaded, Assert.Single(afterRestart.GetStatuses()).Value.State);
        Assert.Null(afterRestart.FindReadyFile(Kind));
        await afterRestart.DownloadAsync(Kind);
        Assert.Equal(ReleaseFileState.Ready, Assert.Single(afterRestart.GetStatuses()).Value.State);
        Assert.Equal(ZipContent, File.ReadAllBytes(keptPath));
    }

    // The older release's file is never served once a newer release is known, so it is deleted at once.
    [Fact]
    public async Task ANewerReleaseDeletesTheOlderReleasesFile()
    {
        ReleaseFileService service = CreateService();
        service.OfferFiles(Files("v1.0", ZipContent));
        await service.DownloadAsync(Kind);

        service.OfferFiles(Files("v1.1", NewerZipContent));
        bool olderFileLeft = Directory.GetFiles(FilesDirectory).Length > 0;
        ReleaseFileStatus newer = Assert.Single(service.GetStatuses()).Value;
        await service.DownloadAsync(Kind);

        Assert.False(olderFileLeft);
        Assert.Equal((ReleaseFileState.NotDownloaded, FakeRelease.Sha256(NewerZipContent)), (newer.State, newer.Sha256));
        ReadyReleaseFile? ready = service.FindReadyFile(Kind);
        Assert.NotNull(ready);
        Assert.Equal(NewerZipContent, await File.ReadAllBytesAsync(ready.Path, TestContext.Current.CancellationToken));
        Assert.Single(Directory.GetFiles(FilesDirectory));
    }

    // A download of the older release that ends after a newer one is known is not kept.
    [Fact]
    public async Task ADownloadOfAnOlderReleaseThatEndsLateIsNotKept()
    {
        ReleaseFileService service = CreateService();
        service.OfferFiles(Files("v1.0", ZipContent));
        _downloads.HoldAnswers();

        Task olderDownload = service.DownloadAsync(Kind);
        service.OfferFiles(Files("v1.1", NewerZipContent));
        _downloads.ReleaseAnswers();
        await olderDownload;

        Assert.Equal(ReleaseFileState.NotDownloaded, Assert.Single(service.GetStatuses()).Value.State);
        Assert.Null(service.FindReadyFile(Kind));
        Assert.Empty(Directory.GetFiles(FilesDirectory));
    }

    [Fact]
    public async Task AWithdrawnReleaseDeletesItsFiles()
    {
        ReleaseFileService service = CreateService();
        service.OfferFiles(Files("v1.0", ZipContent));
        await service.DownloadAsync(Kind);

        service.OfferFiles(new Dictionary<string, GitHubReleaseFile>());

        Assert.Empty(service.GetStatuses());
        Assert.Null(service.FindReadyFile(Kind));
        Assert.Empty(Directory.GetFiles(FilesDirectory));
    }

    // A download the Api did not finish (it was stopped halfway) is not of any use.
    [Fact]
    public void WhatADownloadLeftBehindIsDeleted()
    {
        Directory.CreateDirectory(FilesDirectory);
        File.WriteAllText(Path.Combine(FilesDirectory, FakeRelease.Sha256(ZipContent) + ".downloading"), "half a zip");

        CreateService().OfferFiles(Files("v1.0", ZipContent));

        Assert.Empty(Directory.GetFiles(FilesDirectory));
    }

    [Fact]
    public async Task AKindTheReleaseDoesNotHaveIsNotDownloaded()
    {
        ReleaseFileService service = CreateService();
        service.OfferFiles(Files("v1.0", ZipContent));

        await service.DownloadAsync(ReleaseFileKinds.AndroidArm64AndX64);

        Assert.Null(service.FindReadyFile(ReleaseFileKinds.AndroidArm64AndX64));
        Assert.Equal([Kind], service.GetStatuses().Keys);
    }

    public void Dispose() =>
        _directory.Dispose();

    private static string DownloadPath(string tag) =>
        $"owner/suite/releases/download/{tag}/{ZipName}";

    private Dictionary<string, GitHubReleaseFile> Files(string tag, byte[] content, bool serve = true)
    {
        if (serve)
            _downloads.Serve(DownloadPath(tag), content);

        return new Dictionary<string, GitHubReleaseFile>
        {
            [Kind] = new GitHubReleaseFile(ZipName, content.Length, new Uri("https://github.com/" + DownloadPath(tag)), FakeRelease.Sha256(content))
        };
    }

    // Each service is a new start of the Api, with the same data directory.
    private ReleaseFileService CreateService(TimeSpan? stallTimeout = null) =>
        new ReleaseFileService(
            new ReleaseFileStorage(CreateStorageLocations()),
            new ReleaseFileDownloader(
                new FakeHttpClientFactory(new HttpClient(_downloads)),
                new UpdateSettings("owner/suite", TimeSpan.FromHours(6), TimeSpan.FromMinutes(15), releaseFileStallTimeout: stallTimeout),
                NullLogger<ReleaseFileDownloader>.Instance),
            NullLogger<ReleaseFileService>.Instance);

    private StorageLocations CreateStorageLocations() =>
        new StorageLocations(
            Path.Combine(_directory.Path, "catalog.db"),
            Path.Combine(_directory.Path, "ModLibrary"),
            Path.Combine(_directory.Path, "ships.db"),
            Path.Combine(_directory.Path, "characters.db"),
            Path.Combine(_directory.Path, "Updates"),
            Path.Combine(_directory.Path, "GameFileImport"));
}
