using System.Security.Cryptography;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.ApiContract.Requests.Mods;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Clients;

/// <summary>
/// Downloads a mod's game files, unused files and preview from the mod server onto this PC (the export), streaming each
/// into a file without holding it in memory.
/// </summary>
public sealed class ModDownloadClient
{
    private const int CopyBufferSize = 81920;
    private static readonly TimeSpan ReadTimeout = TimeSpan.FromMinutes(1);

    private readonly ApiRequestSender _sender;

    public ModDownloadClient(ApiRequestSender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// Write the game file <paramref name="fileId"/> of the mod <paramref name="modId"/> into
    /// <paramref name="destination"/>. Returns the SHA-256 of what was written, as lowercase hex, to compare with the
    /// catalog's.
    /// </summary>
    /// <exception cref="ModServerRefusedException"><see cref="ModServerRefusal.NotFound"/>: no such mod or file.</exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="OperationCanceledException">The mod server did not answer in time or stopped sending, or the download was cancelled.</exception>
    /// <exception cref="IOException">Writing to <paramref name="destination"/> failed, or the answer was cut off.</exception>
    public async Task<string> DownloadFileAsync(DiscoveredApi api, Guid modId, Guid fileId, Stream destination, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _sender.SendForDownloadAsync(api, new GetModFileRequest(modId, fileId), cancellationToken);

        return await CopyAsync(response, destination, cancellationToken);
    }

    /// <summary>
    /// Write the unused file <paramref name="fileId"/> of the mod <paramref name="modId"/> into
    /// <paramref name="destination"/>. Returns the SHA-256 of what was written, as lowercase hex, to compare with the
    /// catalog's.
    /// </summary>
    /// <exception cref="ModServerRefusedException"><see cref="ModServerRefusal.NotFound"/>: no such mod or unused file.</exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="OperationCanceledException">The mod server did not answer in time or stopped sending, or the download was cancelled.</exception>
    /// <exception cref="IOException">Writing to <paramref name="destination"/> failed, or the answer was cut off.</exception>
    public async Task<string> DownloadUnusedFileAsync(DiscoveredApi api, Guid modId, Guid fileId, Stream destination, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _sender.SendForDownloadAsync(api, new GetModUnusedFileRequest(modId, fileId), cancellationToken);

        return await CopyAsync(response, destination, cancellationToken);
    }

    /// <summary>
    /// Write the preview image of the mod <paramref name="modId"/> into <paramref name="destination"/>. Returns the
    /// image's content type as the mod server sent it ("image/png"), or null when it sent none.
    /// </summary>
    /// <exception cref="ModServerRefusedException"><see cref="ModServerRefusal.NotFound"/>: no such mod, or it has no preview.</exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="OperationCanceledException">The mod server did not answer in time or stopped sending, or the download was cancelled.</exception>
    /// <exception cref="IOException">Writing to <paramref name="destination"/> failed, or the answer was cut off.</exception>
    public async Task<string?> DownloadPreviewAsync(DiscoveredApi api, Guid modId, Stream destination, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _sender.SendForDownloadAsync(api, new GetModPreviewRequest(modId), cancellationToken);
        await CopyAsync(response, destination, cancellationToken);

        return response.Content.Headers.ContentType?.MediaType;
    }

    // The client's timeout ends with the answer's headers; a mod server that stops sending partway through the content
    // is given up on after the read timeout, counted from the last data that came.
    private static async Task<string> CopyAsync(HttpResponseMessage response, Stream destination, CancellationToken cancellationToken)
    {
        using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        using CancellationTokenSource readCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        await using Stream source = await response.Content.ReadAsStreamAsync(cancellationToken);

        byte[] buffer = new byte[CopyBufferSize];
        int readCount;
        readCancellation.CancelAfter(ReadTimeout);
        while ((readCount = await source.ReadAsync(buffer, readCancellation.Token)) > 0)
        {
            readCancellation.CancelAfter(ReadTimeout);
            hash.AppendData(buffer, 0, readCount);
            await destination.WriteAsync(buffer.AsMemory(0, readCount), cancellationToken);
        }

        return Convert.ToHexStringLower(hash.GetHashAndReset());
    }
}
