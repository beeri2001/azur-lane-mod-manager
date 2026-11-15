using System.Net;
using System.Text.Json;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.Characters.Fetching;
using AzurLaneModManager.Characters;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.Events;
using AzurLaneModManager.FetchableResources;

namespace AzurLaneModManager.DesktopApp.Startup;

/// <summary>
/// The app knows the mod server's characters that are not ships (<see cref="CharacterService"/>) from the moment it finds the mod server, and reads them again each
///  time the mod server holds another version of them (<see cref="FetchableResourceChanged"/>).
/// When they cannot be read, the app keeps the characters it knew.
/// </summary>
public sealed class FetchAndLoadCharacterCatalog : IStartupJob
{
    private readonly FetchableResourceVersionService _fetchableResourceVersionService;
    private readonly CharacterCatalogClient _characterCatalogClient;
    private readonly CharacterService _characterService;

    public string Description => "Reading the mod server's characters";

    public FetchAndLoadCharacterCatalog(FetchableResourceVersionService fetchableResourceVersionService, CharacterCatalogClient characterCatalogClient, CharacterService characterService, IEventBus eventBus)
    {
        _fetchableResourceVersionService = fetchableResourceVersionService;
        _characterCatalogClient = characterCatalogClient;
        _characterService = characterService;

        // Subscribed, and the version check created, before the search starts, so the first find is never missed.
        eventBus.Subscribe<FetchableResourceChanged>(OnFetchableResourceChangedAsync);
    }

    /// <summary>
    /// Reads the characters of a mod server that was found already.
    /// </summary>
    public Task RunAsync() =>
        _fetchableResourceVersionService.CheckAsync();

    private Task OnFetchableResourceChangedAsync(FetchableResourceChanged change) =>
        change.FileName == FetchableResourceNames.Characters ? LoadAsync(change.Api) : Task.CompletedTask;

    private async Task LoadAsync(DiscoveredApi api)
    {
        try
        {
            CharacterData data = await _characterCatalogClient.GetCharactersAsync(api, CancellationToken.None);
            _characterService.Show(data.Characters);
        }
        // The mod server went away or answered something else: the characters known before stay, until it holds another version of them or is found again.
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or WebException or JsonException or ModServerRefusedException)
        {
        }
    }
}
