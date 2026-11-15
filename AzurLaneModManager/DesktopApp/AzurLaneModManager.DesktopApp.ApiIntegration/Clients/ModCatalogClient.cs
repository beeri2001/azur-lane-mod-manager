using System.Net.Http.Json;
using System.Text.Json;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.ApiSearch.Connection;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.Events;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Clients;

/// <summary>
/// Reads the mod server's catalog: every mod's metadata, where a mod's preview image is, and the image itself.
/// </summary>
public sealed class ModCatalogClient
{
    private readonly JsonSerializerOptions _jsonOptions = ApiJson.CreateOptions();
    private readonly HttpClient _httpClient;

    public ModCatalogClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    /// <summary>
    /// Every mod in <paramref name="api"/>'s catalog.
    /// </summary>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or answered with an error.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or <paramref name="cancellationToken"/> was cancelled.</exception>
    /// <exception cref="JsonException">The answer was not a list of mods.</exception>
    public async Task<IReadOnlyList<Mod>> GetModsAsync(DiscoveredApi api, CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = new GetModsRequest().ToHttpRequest(api.BaseUri);
        using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<List<Mod>>(_jsonOptions, cancellationToken) ?? [];
    }

    /// <summary>
    /// Where <paramref name="mod"/>'s preview image is on <paramref name="api"/>.
    /// The address names the mod's revision, which the mod server does not read: a changed mod gets a new address, so whatever shows the image by its address loads it
    ///  again and never keeps one of an earlier revision.
    /// </summary>
    public Uri GetPreviewUri(DiscoveredApi api, Mod mod) =>
        new Uri(api.BaseUri, $"{new GetModPreviewRequest(mod.Id).Path}?revision={mod.Revision}");

    /// <summary>
    /// Where <paramref name="mod"/>'s card image is on <paramref name="api"/>, with the mod's revision in the address as <see cref="GetPreviewUri"/> has it.
    /// </summary>
    public Uri GetCardImageUri(DiscoveredApi api, Mod mod) =>
        new Uri(api.BaseUri, $"{new GetModCardImageRequest(mod.Id).Path}?revision={mod.Revision}");

    /// <summary>
    /// The image file at <paramref name="previewUri"/>, an address from <see cref="GetPreviewUri"/> or <see cref="GetCardImageUri"/>.
    /// </summary>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or answered with an error.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or <paramref name="cancellationToken"/> was cancelled.</exception>
    public Task<byte[]> GetPreviewAsync(Uri previewUri, CancellationToken cancellationToken) =>
        _httpClient.GetByteArrayAsync(previewUri, cancellationToken);

    /// <summary>
    /// Write the image file at <paramref name="imageUri"/>, an address from <see cref="GetPreviewUri"/> or <see cref="GetCardImageUri"/>, to <paramref name="destination"/>.
    /// Returns the image's content type as the mod server sent it ("image/png"), or null when it sent none.
    /// </summary>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or answered with an error.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or <paramref name="cancellationToken"/> was cancelled.</exception>
    /// <exception cref="IOException">Writing to <paramref name="destination"/> failed.</exception>
    public async Task<string?> DownloadImageAsync(Uri imageUri, Stream destination, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _httpClient.GetAsync(imageUri, cancellationToken);
        response.EnsureSuccessStatusCode();
        await response.Content.CopyToAsync(destination, cancellationToken);

        return response.Content.Headers.ContentType?.MediaType;
    }

    public static class Factory
    {
        private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(30);

        /// <summary>
        /// A client for a mod server on this PC or the local network: without the system's proxy, as the identity check.
        /// A request that cannot connect to the found mod server loses it, so the app searches again (<see cref="ApiConnectionLossHandler"/>).
        /// </summary>
        public static ModCatalogClient ForLocalNetwork(ApiSearchState searchState, IEventBus eventBus) =>
            new ModCatalogClient(new HttpClient(new ApiConnectionLossHandler(searchState, eventBus, new SocketsHttpHandler { UseProxy = false })) { Timeout = RequestTimeout });
    }
}
