using System.Net.Http.Json;
using System.Text.Json;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Mods;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.ApiSearch.Discovery;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Clients;

/// <summary>
/// Where a mod's directory is in the mod server's library, and on which machine.
/// </summary>
public sealed class ModDirectoryClient
{
    private readonly ApiRequestSender _sender;
    private readonly JsonSerializerOptions _jsonOptions = ApiJson.CreateOptions();

    public ModDirectoryClient(ApiRequestSender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// Where the directory of the mod <paramref name="modId"/> is in the library of <paramref name="api"/>.
    /// </summary>
    /// <exception cref="ModServerRefusedException">The mod server refused the request (one without this route, or the mod is gone).</exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the read was cancelled.</exception>
    /// <exception cref="JsonException">The answer was not where a directory is.</exception>
    public async Task<ModDirectoryInfo> GetAsync(DiscoveredApi api, Guid modId, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _sender.SendAsync(api, new GetModDirectoryRequest(modId), cancellationToken);

        return await response.Content.ReadFromJsonAsync<ModDirectoryInfo>(_jsonOptions, cancellationToken)
            ?? throw new JsonException("The answer held no directory.");
    }
}
