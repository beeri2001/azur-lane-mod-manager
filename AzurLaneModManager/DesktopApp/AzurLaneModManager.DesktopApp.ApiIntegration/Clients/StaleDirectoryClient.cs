using System.Net.Http.Json;
using System.Text.Json;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.ApiContract.Requests.StaleDirectories;
using AzurLaneModManager.ApiContract.StaleDirectories;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Clients;

/// <summary>
/// The stale directories in the mod server's library: directories no mod and no draft points to, which nothing has
/// written to for a while (what an interrupted upload or delete left behind). The mod server decides which they are, for
/// listing and for deleting alike.
/// </summary>
public sealed class StaleDirectoryClient
{
    private readonly ApiRequestSender _sender;
    private readonly JsonSerializerOptions _jsonOptions = ApiJson.CreateOptions();

    public StaleDirectoryClient(ApiRequestSender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// The stale directories in the library of <paramref name="api"/>, each with its number of files and their size.
    /// </summary>
    /// <exception cref="ModServerRefusedException">The mod server refused the request (one without this route).</exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the read was cancelled.</exception>
    /// <exception cref="JsonException">The answer was not a list of directories.</exception>
    public async Task<IReadOnlyList<StaleDirectoryInfo>> GetAsync(DiscoveredApi api, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _sender.SendAsync(api, new GetStaleDirectoriesRequest(), cancellationToken);

        return await response.Content.ReadFromJsonAsync<List<StaleDirectoryInfo>>(_jsonOptions, cancellationToken)
            ?? throw new JsonException("The answer held no list of directories.");
    }

    /// <summary>
    /// Delete the stale directories in the library of <paramref name="api"/>: exactly those <see cref="GetAsync"/> lists
    /// at that moment. A directory that cannot be deleted (a file in use) is named in the result and does not stop the
    /// others.
    /// </summary>
    /// <exception cref="ModServerRefusedException">The mod server refused the request (one without this route).</exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the delete was cancelled.</exception>
    /// <exception cref="JsonException">The answer was not what the delete did.</exception>
    public async Task<DeleteStaleDirectoriesResult> DeleteAsync(DiscoveredApi api, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _sender.SendAsync(api, new DeleteStaleDirectoriesRequest(), cancellationToken);

        return await response.Content.ReadFromJsonAsync<DeleteStaleDirectoriesResult>(_jsonOptions, cancellationToken)
            ?? throw new JsonException("The answer held no result.");
    }
}
