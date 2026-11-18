using System.Security.Cryptography;
using AzurLaneModManager.ApiContract.Requests.Versions;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Updating;

/// <summary>
/// Downloads the release zip from the mod server into a file, and checks it against the size and the digest the mod server listed.
/// </summary>
public sealed class ReleaseZipDownloader
{
    private const int BufferSize = 81920;
    private const int WholeFilePercentage = 100;
    private static readonly TimeSpan ReadTimeout = TimeSpan.FromMinutes(1);

    private readonly ApiRequestSender _sender;

    public ReleaseZipDownloader(ApiRequestSender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// Writes the zip <paramref name="listedFile"/> describes into <paramref name="zipPath"/>, reporting each whole percentage received to <paramref name="progress"/>.
    /// Reading stops past the listed size, so a mod server that sends more cannot fill the disk.
    /// </summary>
    /// <returns>Whether what arrived is the listed file; when it is not, the caller deletes <paramref name="zipPath"/>.</returns>
    /// <exception cref="ModServerRefusedException">The mod server has no such file for its latest release.</exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, cut off its answer, or failed otherwise (503 while the file is not ready).</exception>
    /// <exception cref="OperationCanceledException">The mod server stopped sending, or the download was cancelled.</exception>
    /// <exception cref="IOException">Writing to <paramref name="zipPath"/> failed.</exception>
    /// <exception cref="UnauthorizedAccessException"><paramref name="zipPath"/> cannot be written.</exception>
    public async Task<bool> DownloadAsync(DiscoveredApi api, ReleaseFileStatus listedFile, string zipPath, IProgress<int>? progress, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _sender.SendForDownloadAsync(api, new GetReleaseFileRequest(ReleaseFileKinds.DesktopAndApiWindowsX64), cancellationToken);
        if (response.Content.Headers.ContentLength is long length && length != listedFile.Size)
            return false;

        using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        using CancellationTokenSource readCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        await using Stream source = await response.Content.ReadAsStreamAsync(cancellationToken);
        await using FileStream target = new FileStream(zipPath, FileMode.Create, FileAccess.Write, FileShare.None, BufferSize, useAsync: true);

        byte[] buffer = new byte[BufferSize];
        long received = 0;
        int reportedPercentage = -1;
        int readCount;
        readCancellation.CancelAfter(ReadTimeout);
        while ((readCount = await ReadAsync(source, buffer, readCancellation.Token)) > 0)
        {
            readCancellation.CancelAfter(ReadTimeout);
            received += readCount;
            if (received > listedFile.Size)
                return false;

            hash.AppendData(buffer, 0, readCount);
            await target.WriteAsync(buffer.AsMemory(0, readCount), cancellationToken);

            int percentage = (int)(received * WholeFilePercentage / listedFile.Size);
            if (percentage != reportedPercentage)
            {
                reportedPercentage = percentage;
                progress?.Report(percentage);
            }
        }

        return received == listedFile.Size && Convert.ToHexStringLower(hash.GetHashAndReset()) == listedFile.Sha256;
    }

    // An answer that is cut off is the mod server's failure, which an IOException from writing the file is not.
    private static async Task<int> ReadAsync(Stream source, byte[] buffer, CancellationToken cancellationToken)
    {
        try
        {
            return await source.ReadAsync(buffer, cancellationToken);
        }
        catch (IOException exception)
        {
            throw new HttpRequestException("The mod server stopped sending the release zip.", exception);
        }
    }
}
