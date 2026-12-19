using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.ModGroups;
using AzurLaneModManager.ApiContract.Requests;
using AzurLaneModManager.ApiContract.Requests.ModGroups;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Groups;

namespace AzurLaneModManager.ModGroups;

/// <summary>
/// Reads and changes the mod groups on the Api.
/// </summary>
public sealed class ModGroupClient
{
    /// <summary>
    /// The name of the <see cref="HttpClient"/> the requests are sent with.
    /// </summary>
    public const string HttpClientName = nameof(ModGroupClient);

    /// <summary>
    /// How long a request may take.
    /// </summary>
    public static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(30);

    private readonly JsonSerializerOptions _jsonOptions = ApiJson.CreateOptions();
    private readonly IHttpClientFactory _httpClientFactory;

    public ModGroupClient(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    /// <summary>
    /// Every group on <paramref name="api"/> with its members.
    /// </summary>
    /// <exception cref="HttpRequestException">The Api could not be reached, or answered with an error.</exception>
    /// <exception cref="TaskCanceledException">The Api did not answer in time, or <paramref name="cancellationToken"/> was cancelled.</exception>
    /// <exception cref="JsonException">The answer was not a list of groups.</exception>
    public async Task<IReadOnlyList<ModGroup>> GetGroupsAsync(DiscoveredApi api, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await SendAsync(api, new GetModGroupsRequest(), cancellationToken);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<List<ModGroup>>(_jsonOptions, cancellationToken) ?? [];
    }

    /// <summary>
    /// The mods on <paramref name="api"/> with one of <paramref name="modIds"/>; a mod that is gone is left out.
    /// </summary>
    /// <exception cref="HttpRequestException">The Api could not be reached, or answered with an error.</exception>
    /// <exception cref="TaskCanceledException">The Api did not answer in time, or <paramref name="cancellationToken"/> was cancelled.</exception>
    /// <exception cref="JsonException">The answer was not a list of mods.</exception>
    public async Task<IReadOnlyList<Mod>> FindModsAsync(DiscoveredApi api, IReadOnlyCollection<Guid> modIds, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await SendAsync(api, new GetModsRequest(), cancellationToken);
        response.EnsureSuccessStatusCode();
        List<Mod> mods = await response.Content.ReadFromJsonAsync<List<Mod>>(_jsonOptions, cancellationToken) ?? [];

        IEnumerable<Mod> query =
            from mod in mods
            where modIds.Contains(mod.Id)
            select mod;

        return query.ToList();
    }

    /// <summary>
    /// Add mods to a group, all of them or none; the members in <paramref name="replacedModIds"/> leave it when they are in the way.
    /// Returns the mods in the way when that stopped it, or null when the mods are in the group.
    /// </summary>
    /// <exception cref="HttpRequestException">
    /// The Api could not be reached, or answered with an error: <see cref="HttpStatusCode.NotFound"/> when there is no such group or mod.
    /// </exception>
    /// <exception cref="TaskCanceledException">The Api did not answer in time, or <paramref name="cancellationToken"/> was cancelled.</exception>
    /// <exception cref="JsonException">The answer did not say which mods are in the way.</exception>
    public async Task<ModGroupAddConflict?> AddModsAsync(
        DiscoveredApi api, Guid groupId, IReadOnlyList<Guid> modIds, IReadOnlyList<Guid> replacedModIds, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await SendAsync(api, new AddModsToGroupRequest(groupId, modIds, replacedModIds), cancellationToken);
        if (response.StatusCode == HttpStatusCode.Conflict)
        {
            return await response.Content.ReadFromJsonAsync<ModGroupAddConflict>(_jsonOptions, cancellationToken)
                ?? throw new JsonException("The answer named no mods.");
        }

        response.EnsureSuccessStatusCode();
        return null;
    }

    /// <summary>
    /// Take a mod out of a group; one that is not in it is no problem.
    /// </summary>
    /// <exception cref="HttpRequestException">
    /// The Api could not be reached, or answered with an error: <see cref="HttpStatusCode.NotFound"/> when there is no such group.
    /// </exception>
    /// <exception cref="TaskCanceledException">The Api did not answer in time, or <paramref name="cancellationToken"/> was cancelled.</exception>
    public async Task RemoveModAsync(DiscoveredApi api, Guid groupId, Guid modId, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await SendAsync(api, new RemoveModFromGroupRequest(groupId, modId), cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    private async Task<HttpResponseMessage> SendAsync(DiscoveredApi api, ApiRequest request, CancellationToken cancellationToken)
    {
        using HttpRequestMessage httpRequest = request.ToHttpRequest(api.BaseUri);

        return await _httpClientFactory.CreateClient(HttpClientName).SendAsync(httpRequest, cancellationToken);
    }
}
