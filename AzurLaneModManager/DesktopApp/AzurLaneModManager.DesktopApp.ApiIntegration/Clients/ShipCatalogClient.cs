using System.Net.Http.Json;
using System.Text.Json;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.ApiContract.Requests.Ships;
using AzurLaneModManager.Ships;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Clients;

/// <summary>
/// Reads the mod server's ship catalog: the game's ships with their skins.
/// </summary>
public sealed class ShipCatalogClient
{
    private readonly ApiRequestSender _sender;
    private readonly JsonSerializerOptions _jsonOptions = ApiJson.CreateOptions();

    public ShipCatalogClient(ApiRequestSender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// The ships <paramref name="api"/> knows, with the version of its ship data; none (and an empty version) while it has
    /// not fetched any yet.
    /// </summary>
    /// <exception cref="ModServerRefusedException">The mod server refused the request for a reason it names.</exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the request was cancelled.</exception>
    /// <exception cref="JsonException">The answer was not ship data.</exception>
    public async Task<ShipData> GetShipsAsync(DiscoveredApi api, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _sender.SendAsync(api, new GetShipsRequest(), cancellationToken);

        return await response.Content.ReadFromJsonAsync<ShipData>(_jsonOptions, cancellationToken)
            ?? throw new JsonException("The answer held no ship data.");
    }
}
