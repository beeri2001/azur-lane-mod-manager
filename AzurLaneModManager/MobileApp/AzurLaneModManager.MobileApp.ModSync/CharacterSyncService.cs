using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Requests.Characters;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.Characters.Fetching;
using AzurLaneModManager.Characters;
using AzurLaneModManager.Characters.Data;
using AzurLaneModManager.Events;
using AzurLaneModManager.FetchableResources;

namespace AzurLaneModManager.MobileApp.ModSync;

/// <summary>
/// Copies the Api's characters that are not ships to the phone's own character catalog each time the Api holds another version of them
///  (<see cref="FetchableResourceChanged"/>, also when the Api is found), so the phone knows the characters without the Api, and shows them
///  (<see cref="CharacterService"/>).
/// Separate from the mods' sync and the ships': the characters have no part in their status or progress.
/// When the characters cannot be fetched, or the Api has none, the phone keeps the characters it has.
/// </summary>
public sealed class CharacterSyncService
{
    /// <summary>
    /// The name of the <see cref="HttpClient"/> the sync talks to the Api with.
    /// </summary>
    public const string HttpClientName = nameof(CharacterSyncService);

    private static readonly JsonSerializerOptions JsonOptions = ApiJson.CreateOptions();

    private readonly IApiDiscovery _apiDiscovery;
    private readonly CharacterCatalogStore _characterCatalogStore;
    private readonly CharacterService _characterService;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly SemaphoreSlim _syncLock = new(1, 1);

    /// <param name="apiDiscovery">Finds the Api to sync with.</param>
    /// <param name="characterCatalogStore">The phone's character catalog.</param>
    /// <param name="characterService">Where the phone's characters are shown.</param>
    /// <param name="eventBus">Tells when the Api holds another version of the characters.</param>
    /// <param name="httpClientFactory">Creates the client that talks to the Api (<see cref="HttpClientName"/>); its timeout is how long a request may take.</param>
    public CharacterSyncService(IApiDiscovery apiDiscovery, CharacterCatalogStore characterCatalogStore, CharacterService characterService, IEventBus eventBus, IHttpClientFactory httpClientFactory)
    {
        _apiDiscovery = apiDiscovery;
        _characterCatalogStore = characterCatalogStore;
        _characterService = characterService;
        _httpClientFactory = httpClientFactory;

        eventBus.Subscribe<FetchableResourceChanged>(OnFetchableResourceChangedAsync);
    }

    /// <summary>
    /// Show the characters the phone's character catalog holds, without the Api.
    /// Waits for a sync that is running, so it never shows characters older than those the sync shows.
    /// </summary>
    public async Task LoadAsync()
    {
        await _syncLock.WaitAsync();
        try
        {
            IReadOnlyList<Character> characters = await _characterCatalogStore.GetCharactersAsync(CancellationToken.None);
            _characterService.Show(characters);
        }
        finally
        {
            _syncLock.Release();
        }
    }

    /// <summary>
    /// Copy the characters of the Api that discovery found, unless the phone holds their version already, and show them.
    /// Waits for a sync or a load that is running.
    /// </summary>
    public async Task SyncAsync()
    {
        await _syncLock.WaitAsync();
        try
        {
            if (_apiDiscovery.Api is DiscoveredApi api)
                await SyncWithApiAsync(api);
        }
        finally
        {
            _syncLock.Release();
        }
    }

    private Task OnFetchableResourceChangedAsync(FetchableResourceChanged change) =>
        change.FileName == FetchableResourceNames.Characters ? SyncAsync() : Task.CompletedTask;

    private async Task SyncWithApiAsync(DiscoveredApi api)
    {
        CharacterData data;
        try
        {
            data = await FetchCharactersAsync(api);
        }
        // An error status is an HttpRequestException too; HttpIOException (an answer cut off) is an IOException.
        catch (Exception exception) when (exception is HttpRequestException or HttpIOException or TaskCanceledException or WebException or JsonException)
        {
            return;
        }

        // An Api that has not fetched any characters yet has no version.
        if (string.IsNullOrEmpty(data.Version))
            return;

        if (await _characterCatalogStore.GetVersionAsync(CancellationToken.None) == data.Version)
            return;

        await _characterCatalogStore.ReplaceAsync(data, CancellationToken.None);
        _characterService.Show(data.Characters);
    }

    private async Task<CharacterData> FetchCharactersAsync(DiscoveredApi api)
    {
        using HttpRequestMessage request = new GetCharactersRequest().ToHttpRequest(api.BaseUri);
        using HttpResponseMessage response = await _httpClientFactory.CreateClient(HttpClientName).SendAsync(request);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<CharacterData>(JsonOptions)
            ?? throw new JsonException("The answer held no character data.");
    }
}
