using System.Security.Cryptography;

namespace AzurLaneModManager.Api.Updates;

/// <summary>
/// Downloads a file of a release from where GitHub offers it, and keeps it only when it is the file the release lists: its size and its SHA-256 digest.
/// It downloads with its own client (<see cref="HttpClientName"/>), without a time limit for the whole file (a large file on a slow connection would never meet it): a
///  download fails when it receives nothing for <see cref="UpdateSettings.ReleaseFileStallTimeout"/> instead.
/// </summary>
public sealed class ReleaseFileDownloader
{
    /// <summary>
    /// The name of the <see cref="HttpClient"/> the downloads use, registered without a time limit.
    /// </summary>
    public const string HttpClientName = "ReleaseFiles";

    private const int BufferSize = 81920;

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly UpdateSettings _settings;
    private readonly ILogger<ReleaseFileDownloader> _logger;

    public ReleaseFileDownloader(IHttpClientFactory httpClientFactory, UpdateSettings settings, ILogger<ReleaseFileDownloader> logger)
    {
        _httpClientFactory = httpClientFactory;
        _settings = settings;
        _logger = logger;
    }

    /// <summary>
    /// Downloads <paramref name="file"/> into <paramref name="downloadingPath"/>, and moves it to <paramref name="path"/> once it is checked.
    /// A download that fails leaves nothing behind; the log says why it failed.
    /// </summary>
    /// <returns>Whether the file was downloaded and is the file the release lists.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public async Task<bool> DownloadAsync(GitHubReleaseFile file, string downloadingPath, string path, CancellationToken cancellationToken)
    {
        try
        {
            if (!HasRoomFor(downloadingPath, file.Size))
            {
                _logger.LogWarning("There is no room for {Name} ({Size} bytes) of the latest release.", file.Name, file.Size);
                return false;
            }

            if (!await DownloadCheckedAsync(file, downloadingPath, cancellationToken))
                return false;

            File.Move(downloadingPath, path, overwrite: true);
            return true;
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or UnauthorizedAccessException || exception is OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(exception, "{Name} of the latest release could not be downloaded.", file.Name);
            return false;
        }
        finally
        {
            DeleteIfLeft(downloadingPath);
        }
    }

    // Reading stops past the listed size, so a host that sends more cannot fill the disk.
    private async Task<bool> DownloadCheckedAsync(GitHubReleaseFile file, string downloadingPath, CancellationToken cancellationToken)
    {
        HttpClient httpClient = _httpClientFactory.CreateClient(HttpClientName);
        using CancellationTokenSource stall = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        stall.CancelAfter(_settings.ReleaseFileStallTimeout);
        using HttpResponseMessage response = await httpClient.GetAsync(file.DownloadAddress, HttpCompletionOption.ResponseHeadersRead, stall.Token);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("GitHub answered {Status} for {Name} of the latest release.", (int)response.StatusCode, file.Name);
            return false;
        }

        if (response.Content.Headers.ContentLength is long length && length != file.Size)
            return RefuseAsNotListed(file);

        await using Stream body = await response.Content.ReadAsStreamAsync(stall.Token);
        using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        long received = 0;
        await using (FileStream output = new FileStream(downloadingPath, FileMode.Create, FileAccess.Write, FileShare.None, BufferSize, useAsync: true))
        {
            byte[] buffer = new byte[BufferSize];
            while (true)
            {
                stall.CancelAfter(_settings.ReleaseFileStallTimeout);
                int read = await body.ReadAsync(buffer, stall.Token);
                if (read == 0)
                    break;

                received += read;
                if (received > file.Size)
                    return RefuseAsNotListed(file);

                hash.AppendData(buffer, 0, read);
                await output.WriteAsync(buffer.AsMemory(0, read), stall.Token);
            }

            // On the disk before the file is moved into place, so a power cut cannot leave a kept file whose content was never written.
            output.Flush(flushToDisk: true);
        }

        if (received != file.Size || Convert.ToHexStringLower(hash.GetHashAndReset()) != file.Sha256)
            return RefuseAsNotListed(file);

        return true;
    }

    private bool RefuseAsNotListed(GitHubReleaseFile file)
    {
        _logger.LogWarning("{Name} as GitHub gave it is not the file the latest release lists: its size or its digest differs.", file.Name);
        return false;
    }

    // A drive whose free space cannot be read is tried anyway: writing then fails if there is no room.
    private static bool HasRoomFor(string path, long size)
    {
        try
        {
            string? root = Path.GetPathRoot(Path.GetFullPath(path));
            return root is null || new DriveInfo(root).AvailableFreeSpace > size;
        }
        catch (Exception exception) when (exception is ArgumentException or IOException or UnauthorizedAccessException)
        {
            return true;
        }
    }

    private void DeleteIfLeft(string downloadingPath)
    {
        try
        {
            File.Delete(downloadingPath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "An unfinished download of the latest release could not be deleted.");
        }
    }
}
