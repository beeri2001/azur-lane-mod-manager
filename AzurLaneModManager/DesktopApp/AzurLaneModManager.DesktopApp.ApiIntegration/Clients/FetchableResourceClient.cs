using System.Net.Http.Json;
using System.Text.Json;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Requests;
using AzurLaneModManager.ApiContract.Requests.FetchableResources;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.ApiSearch.Discovery;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Clients;

/// <summary>
/// The mod server's fetchable resources (the ship and character lists): the version it holds of each and how its last fetch ended, and having it fetch them now.
/// </summary>
public sealed class FetchableResourceClient
{
    private readonly ApiRequestSender _sender;
    private readonly JsonSerializerOptions _jsonOptions = ApiJson.CreateOptions();

    public FetchableResourceClient(ApiRequestSender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// The version of each resource <paramref name="api"/> holds, and how its last fetch ended.
    /// </summary>
    /// <exception cref="ModServerRefusedException">The mod server refused the request (one without this route).</exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the read was cancelled.</exception>
    /// <exception cref="JsonException">The answer was not the resources' versions.</exception>
    public Task<FetchableResourceVersions> GetVersionsAsync(DiscoveredApi api, CancellationToken cancellationToken) =>
        SendAsync(api, new GetFetchableResourceVersionsRequest(), cancellationToken);

    /// <summary>
    /// Have <paramref name="api"/> fetch every resource now, and return what it holds afterwards and how each fetch ended.
    /// </summary>
    /// <exception cref="ModServerRefusedException">The mod server refused the request (one without this route).</exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the request was cancelled.</exception>
    /// <exception cref="JsonException">The answer was not the resources' versions.</exception>
    public Task<FetchableResourceVersions> RefreshAsync(DiscoveredApi api, CancellationToken cancellationToken) =>
        SendAsync(api, new RefreshFetchableResourcesRequest(), cancellationToken);

    /// <summary>
    /// Have <paramref name="api"/> fetch the resources it did not fetch a moment ago, and return what it holds afterwards and how each last fetch ended.
    /// </summary>
    /// <exception cref="ModServerRefusedException">The mod server refused the request (one without this route).</exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the request was cancelled.</exception>
    /// <exception cref="JsonException">The answer was not the resources' versions.</exception>
    public Task<FetchableResourceVersions> RefreshOutdatedAsync(DiscoveredApi api, CancellationToken cancellationToken) =>
        SendAsync(api, new RefreshOutdatedFetchableResourcesRequest(), cancellationToken);

    private async Task<FetchableResourceVersions> SendAsync(DiscoveredApi api, ApiRequest request, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _sender.SendAsync(api, request, cancellationToken);

        return await response.Content.ReadFromJsonAsync<FetchableResourceVersions>(_jsonOptions, cancellationToken)
            ?? throw new JsonException("The answer held no fetchable resource versions.");
    }
}
