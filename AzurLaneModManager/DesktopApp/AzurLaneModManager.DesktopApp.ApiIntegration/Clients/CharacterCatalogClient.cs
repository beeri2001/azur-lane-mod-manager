using System.Net.Http.Json;
using System.Text.Json;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Requests.Characters;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.Characters.Fetching;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Clients;

/// <summary>
/// Reads the mod server's character catalog: the game's characters that are not ships, with their paintings and outfits.
/// </summary>
public sealed class CharacterCatalogClient
{
    private readonly ApiRequestSender _sender;
    private readonly JsonSerializerOptions _jsonOptions = ApiJson.CreateOptions();

    public CharacterCatalogClient(ApiRequestSender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// The characters <paramref name="api"/> knows, with the version of its character data; none (and an empty version) while it has not fetched any yet.
    /// </summary>
    /// <exception cref="ModServerRefusedException">The mod server refused the request for a reason it names.</exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the request was cancelled.</exception>
    /// <exception cref="JsonException">The answer was not character data.</exception>
    public async Task<CharacterData> GetCharactersAsync(DiscoveredApi api, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _sender.SendAsync(api, new GetCharactersRequest(), cancellationToken);

        return await response.Content.ReadFromJsonAsync<CharacterData>(_jsonOptions, cancellationToken)
            ?? throw new JsonException("The answer held no character data.");
    }
}
