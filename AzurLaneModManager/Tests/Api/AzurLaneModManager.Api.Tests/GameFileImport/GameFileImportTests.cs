using System.Net;
using System.Security.Cryptography;
using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.GameFileImport;
using AzurLaneModManager.ApiContract.Requests.GameFileImport;
using AzurLaneModManager.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Api.Tests.GameFileImport;

/// <summary>
/// The pending import: the game files the phone sends, kept by the mod server until the desktop app has downloaded and imported them.
/// </summary>
public sealed class GameFileImportTests
{
    private const string PaintingPath = "AssetBundles/painting/test_1";
    private const string FacePath = "AssetBundles/paintingface/test_1";
    private static readonly byte[] PaintingContent = [1, 2, 3, 4];
    private static readonly byte[] FaceContent = [5, 6, 7];

    [Fact]
    public async Task StoresASentFileAndAnswersItsSizeAndHash()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);

        GameFileImportReceipt receipt = await SendAsync(host, PaintingPath, PaintingContent);

        Assert.Equal(PaintingPath, receipt.TargetPath);
        Assert.Equal(PaintingContent.Length, receipt.Length);
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(PaintingContent)), receipt.ContentHash);
        string storedPath = Path.Combine(host.Services.GetRequiredService<StorageLocations>().GameFileImportDirectory, "Files", "AssetBundles", "painting", "test_1");
        Assert.Equal(PaintingContent, await File.ReadAllBytesAsync(storedPath, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task SendingAFileAgainReplacesIt()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        await SendAsync(host, PaintingPath, PaintingContent);

        await SendAsync(host, PaintingPath, FaceContent);

        GameFileImportFile file = Assert.Single(await ListAsync(host));
        Assert.Equal(FaceContent.Length, file.Length);
        Assert.Equal(FaceContent, await DownloadAsync(host, PaintingPath));
    }

    [Fact]
    public async Task ListsEverySentFile()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        await SendAsync(host, PaintingPath, PaintingContent);
        await SendAsync(host, FacePath, FaceContent);

        List<GameFileImportFile> files = await ListAsync(host);

        Assert.Equal([PaintingPath, FacePath], files.Select(file => file.TargetPath).Order(StringComparer.Ordinal));
        Assert.Equal(PaintingContent.Length, files.Single(file => file.TargetPath == PaintingPath).Length);
    }

    [Fact]
    public async Task TheListIsEmptyWhenNothingWasSent()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);

        Assert.Empty(await ListAsync(host));
    }

    [Fact]
    public async Task AFileThatBreaksOffOnTheWayIsNotListed()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);

        await Assert.ThrowsAnyAsync<Exception>(() => host.SendAsync(new UploadGameFileImportFileRequest(PaintingPath, new BreakingStream())));

        Assert.Empty(await ListAsync(host));
    }

    [Fact]
    public async Task AFileThatIsNotThereIsNotFound()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);

        using HttpResponseMessage response = await host.SendAsync(new GetGameFileImportFileRequest(PaintingPath));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("AssetBundles\\..\\..\\outside")]
    [InlineData("C:\\outside")]
    [InlineData("AssetBundles/painting/test_1.receiving")]
    public async Task APathThatIsNotAPlainRelativePathIsRefused(string targetPath)
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);

        using HttpResponseMessage response = await host.SendAsync(new UploadGameFileImportFileRequest(targetPath, new MemoryStream(PaintingContent)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(await ListAsync(host));
    }

    [Fact]
    public async Task DeletesTheListedFiles()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        await SendAsync(host, PaintingPath, PaintingContent);
        await SendAsync(host, FacePath, FaceContent);
        List<GameFileImportFile> files = await ListAsync(host);

        using HttpResponseMessage response = await host.SendAsync(new DeleteGameFileImportFilesRequest(files));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await ListAsync(host));
        string importDirectory = host.Services.GetRequiredService<StorageLocations>().GameFileImportDirectory;
        Assert.Empty(Directory.EnumerateFileSystemEntries(importDirectory));
    }

    [Fact]
    public async Task AFileSentAgainSinceItWasListedIsNotDeleted()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        await SendAsync(host, PaintingPath, PaintingContent);
        await SendAsync(host, FacePath, FaceContent);
        List<GameFileImportFile> files = await ListAsync(host);
        await SendAsync(host, FacePath, [8, 8, 8, 8, 8, 8]);

        await host.SendAsync(new DeleteGameFileImportFilesRequest(files));

        GameFileImportFile left = Assert.Single(await ListAsync(host));
        Assert.Equal(FacePath, left.TargetPath);
        Assert.Equal(6, left.Length);
    }

    // The game's own layout of a modded painting, which the phone sends with its layers for the preview, and which is no part of a mod (user, 2026-12-01).
    [Fact]
    public async Task KeepsAReferenceFileApartFromTheFileAtTheSamePath()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        await SendAsync(host, PaintingPath, PaintingContent);

        GameFileImportReceipt receipt = await SendReferenceAsync(host, PaintingPath, FaceContent);

        Assert.Equal(PaintingPath, receipt.TargetPath);
        Assert.Equal(FaceContent.Length, receipt.Length);
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(FaceContent)), receipt.ContentHash);
        List<GameFileImportFile> files = await ListAsync(host);
        Assert.Equal([(PaintingPath, false, PaintingContent.Length), (PaintingPath, true, FaceContent.Length)], files.Select(file => (file.TargetPath, file.IsReference, (int)file.Length)).OrderBy(file => file.IsReference));
        Assert.Equal(PaintingContent, await DownloadAsync(host, PaintingPath));
        Assert.Equal(FaceContent, await DownloadReferenceAsync(host, PaintingPath));
    }

    [Fact]
    public async Task AReferenceFileThatIsNotThereIsNotFound()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        await SendAsync(host, PaintingPath, PaintingContent);

        using HttpResponseMessage response = await host.SendAsync(new GetGameFileImportReferenceRequest(PaintingPath));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // The files and the reference files are kept in directories of their own inside the import's (user, 2026-12-01), so any path of a file stays a file's.
    [Fact]
    public async Task AFilesPathStartingLikeTheReferenceFilesDirectoryIsAFile()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        const string targetPath = "References/AssetBundles/painting/test_1";

        await SendAsync(host, targetPath, PaintingContent);

        GameFileImportFile file = Assert.Single(await ListAsync(host));
        Assert.Equal((targetPath, false), (file.TargetPath, file.IsReference));
        Assert.Equal(PaintingContent, await DownloadAsync(host, targetPath));
    }

    [Fact]
    public async Task StoresASentReferenceFileInTheReferencesDirectory()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);

        await SendReferenceAsync(host, PaintingPath, PaintingContent);

        string storedPath = Path.Combine(host.Services.GetRequiredService<StorageLocations>().GameFileImportDirectory, "References", "AssetBundles", "painting", "test_1");
        Assert.Equal(PaintingContent, await File.ReadAllBytesAsync(storedPath, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AReferenceFilesPathThatIsNotAPlainRelativePathIsRefused()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);

        using HttpResponseMessage response = await host.SendAsync(new UploadGameFileImportReferenceRequest("AssetBundles\\..\\..\\outside", new MemoryStream(PaintingContent)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(await ListAsync(host));
    }

    [Fact]
    public async Task DeletesTheListedReferenceFilesWithTheFiles()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        await SendAsync(host, PaintingPath, PaintingContent);
        await SendReferenceAsync(host, PaintingPath, FaceContent);
        await SendReferenceAsync(host, FacePath, FaceContent);
        List<GameFileImportFile> files = await ListAsync(host);

        using HttpResponseMessage response = await host.SendAsync(new DeleteGameFileImportFilesRequest(files));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await ListAsync(host));
        string importDirectory = host.Services.GetRequiredService<StorageLocations>().GameFileImportDirectory;
        Assert.Empty(Directory.EnumerateFileSystemEntries(importDirectory));
    }

    // Deleting the file at a path leaves the reference file at the same path, which the list did not name.
    [Fact]
    public async Task DeletingAFileLeavesTheReferenceFileAtItsPath()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        await SendAsync(host, PaintingPath, PaintingContent);
        await SendReferenceAsync(host, PaintingPath, FaceContent);
        List<GameFileImportFile> files = await ListAsync(host);

        await host.SendAsync(new DeleteGameFileImportFilesRequest(files.Where(file => !file.IsReference).ToList()));

        GameFileImportFile left = Assert.Single(await ListAsync(host));
        Assert.True(left.IsReference);
    }

    private static async Task<GameFileImportReceipt> SendReferenceAsync(ApiTestHost host, string targetPath, byte[] content)
    {
        using HttpResponseMessage response = await host.SendAsync(new UploadGameFileImportReferenceRequest(targetPath, new MemoryStream(content)));

        return await ApiTestHost.ReadJsonAsync<GameFileImportReceipt>(response);
    }

    private static async Task<byte[]> DownloadReferenceAsync(ApiTestHost host, string targetPath)
    {
        using HttpResponseMessage response = await host.SendAsync(new GetGameFileImportReferenceRequest(targetPath));
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);
    }

    private static async Task<GameFileImportReceipt> SendAsync(ApiTestHost host, string targetPath, byte[] content)
    {
        using HttpResponseMessage response = await host.SendAsync(new UploadGameFileImportFileRequest(targetPath, new MemoryStream(content)));

        return await ApiTestHost.ReadJsonAsync<GameFileImportReceipt>(response);
    }

    private static async Task<List<GameFileImportFile>> ListAsync(ApiTestHost host)
    {
        using HttpResponseMessage response = await host.SendAsync(new GetGameFileImportRequest());

        return await ApiTestHost.ReadJsonAsync<List<GameFileImportFile>>(response);
    }

    private static async Task<byte[]> DownloadAsync(ApiTestHost host, string targetPath)
    {
        using HttpResponseMessage response = await host.SendAsync(new GetGameFileImportFileRequest(targetPath));
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);
    }

    // Gives a few bytes, then fails, as a connection that drops while the file is on its way.
    private sealed class BreakingStream : Stream
    {
        private bool _gaveBytes;

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (_gaveBytes)
                throw new IOException("The test broke the connection off.");

            _gaveBytes = true;
            buffer.Span[..4].Fill(1);
            return ValueTask.FromResult(4);
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

        public override int Read(byte[] buffer, int offset, int count) =>
            throw new NotSupportedException();

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin) =>
            throw new NotSupportedException();

        public override void SetLength(long value) =>
            throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) =>
            throw new NotSupportedException();
    }
}
