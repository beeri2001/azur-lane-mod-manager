using System.Net.Http.Json;
using System.Text.Json;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.LibraryStorage;
using AzurLaneModManager.ApiContract.Requests.LibraryStorage;
using AzurLaneModManager.ApiSearch.Discovery;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Clients;

/// <summary>
/// The size of the mod server's library and the space on its disk.
/// Only the mod server can tell: it may run on another machine.
/// </summary>
public sealed class LibraryStorageClient
{
    private readonly ApiRequestSender _sender;
    private readonly JsonSerializerOptions _jsonOptions = ApiJson.CreateOptions();

    public LibraryStorageClient(ApiRequestSender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// The size of the library of <paramref name="api"/> and the space on its disk.
    /// The mod server reads the length of every file for it, so it is for now and then, not for asking every few seconds (see <see cref="GetDiskSpaceAsync"/>).
    /// </summary>
    /// <exception cref="ModServerRefusedException">The mod server refused the request (one without this route).</exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the read was cancelled.</exception>
    /// <exception cref="JsonException">The answer was not the library's storage.</exception>
    public async Task<LibraryStorageInfo> GetLibraryStorageAsync(DiscoveredApi api, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _sender.SendAsync(api, new GetLibraryStorageRequest(), cancellationToken);

        return await response.Content.ReadFromJsonAsync<LibraryStorageInfo>(_jsonOptions, cancellationToken)
            ?? throw new JsonException("The answer held no library storage.");
    }

    /// <summary>
    /// The space on the disk that holds the library of <paramref name="api"/>: quick, so it can be asked every few seconds.
    /// </summary>
    /// <exception cref="ModServerRefusedException">The mod server refused the request (one without this route).</exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the read was cancelled.</exception>
    /// <exception cref="JsonException">The answer was not the disk's space.</exception>
    public async Task<DiskSpaceInfo> GetDiskSpaceAsync(DiscoveredApi api, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _sender.SendAsync(api, new GetDiskSpaceRequest(), cancellationToken);

        return await response.Content.ReadFromJsonAsync<DiskSpaceInfo>(_jsonOptions, cancellationToken)
            ?? throw new JsonException("The answer held no disk space.");
    }
}
