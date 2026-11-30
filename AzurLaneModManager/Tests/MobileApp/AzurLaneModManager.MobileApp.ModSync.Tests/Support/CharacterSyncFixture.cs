using System.Text;
using AzurLaneModManager.Api.Characters;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.Characters.Fetching;
using AzurLaneModManager.Characters;
using AzurLaneModManager.Characters.Data;
using AzurLaneModManager.Events;
using AzurLaneModManager.Tests.Support.Bundles;
using AzurLaneModManager.Tests.Support.Catalogs;
using AzurLaneModManager.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.MobileApp.ModSync.Tests.Support;

/// <summary>
/// A <see cref="CharacterSyncService"/> wired up the way the app does it, with the real Api running in-process over a temporary directory and the phone's character
///  catalog in another.
/// Requests pass through a <see cref="FaultInjectingHandler"/>, and discovery is faked.
/// Dispose to stop the Api and delete everything.
/// </summary>
internal sealed class CharacterSyncFixture : IAsyncDisposable
{
    private readonly TemporaryDirectory _apiDirectory;
    private readonly CharacterCatalogFixture _phoneCatalog;
    private readonly HttpClient _httpClient;

    private CharacterSyncFixture(TemporaryDirectory apiDirectory, ApiTestHost api)
    {
        _apiDirectory = apiDirectory;
        Api = api;

        _phoneCatalog = new CharacterCatalogFixture();
        _httpClient = api.CreateClient(Handler);
        Discovery = new FakeApiDiscovery { State = ApiDiscoveryState.Found, Api = new DiscoveredApi("Test Api", _httpClient.BaseAddress!) };
        EventBus = new EventBus(null, HandlerFailures.Add);
        CharacterService = new CharacterService(EventBus);
        CharacterSyncService = new CharacterSyncService(Discovery, PhoneCatalog, CharacterService, EventBus, new FakeHttpClientFactory(_httpClient));
    }

    public ApiTestHost Api { get; }

    public FaultInjectingHandler Handler { get; } = new FaultInjectingHandler();

    public FakeApiDiscovery Discovery { get; }

    public EventBus EventBus { get; }

    public CharacterService CharacterService { get; }

    public CharacterSyncService CharacterSyncService { get; }

    /// <summary>
    /// What the event handlers threw; each test runs one sync at a time, so no lock is needed.
    /// </summary>
    public List<Exception> HandlerFailures { get; } = [];

    /// <summary>
    /// The phone's character catalog.
    /// </summary>
    public CharacterCatalogStore PhoneCatalog => _phoneCatalog.CharacterCatalogStore;

    /// <summary>
    /// Give the Api the character data <paramref name="version"/> with one character of each of <paramref name="characterIds"/>, as if it had fetched it.
    /// </summary>
    public async Task SetCharactersOnApiAsync(string version, params int[] characterIds)
    {
        using MemoryStream content = new MemoryStream(Encoding.UTF8.GetBytes(BuildJson(version, characterIds)));
        await Api.Services.GetRequiredService<CharacterCatalogService>().ApplyAsync(content, TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Give the phone's character catalog the character data <paramref name="version"/> with one character of each of <paramref name="characterIds"/>, as an earlier
    ///  sync would have.
    /// </summary>
    public async Task SetCharactersOnPhoneAsync(string version, params int[] characterIds)
    {
        using MemoryStream content = new MemoryStream(Encoding.UTF8.GetBytes(BuildJson(version, characterIds)));
        CharacterData data = await new CharacterDataReader().ReadAsync(content, TestContext.Current.CancellationToken);
        await PhoneCatalog.ReplaceAsync(data, TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// The version and the character ids the phone's character catalog holds, as "version: id, id".
    /// </summary>
    public async Task<string> DescribePhoneCharactersAsync()
    {
        CharacterData data = await PhoneCatalog.GetDataAsync(TestContext.Current.CancellationToken);

        return $"{data.Version}: {string.Join(", ", data.Characters.Select(character => character.Id))}";
    }

    public async ValueTask DisposeAsync()
    {
        _httpClient.Dispose();
        Handler.Dispose();
        await Api.DisposeAsync();
        await _phoneCatalog.DisposeAsync();
        _apiDirectory.Dispose();
    }

    private static string BuildJson(string version, int[] characterIds)
    {
        IEnumerable<string> characters =
            from characterId in characterIds
            select $$"""{ "id": {{characterId}}, "englishName": "Character {{characterId}}", "mainPaintingKey": "character_{{characterId}}", "paintings": [ { "paintingKey": "character_{{characterId}}" } ] }""";

        return $$"""{ "version": "{{version}}", "characters": [ {{string.Join(", ", characters)}} ] }""";
    }

    /// <summary>
    /// Starts the fixture.
    /// </summary>
    public static class Factory
    {
        /// <summary>
        /// Start an Api without characters and a phone that has none, with discovery having found the Api.
        /// </summary>
        public static async Task<CharacterSyncFixture> StartAsync()
        {
            TemporaryDirectory apiDirectory = new TemporaryDirectory();
            try
            {
                ApiTestHost api = await ApiTestHost.StartAsync(apiDirectory.Path);

                return new CharacterSyncFixture(apiDirectory, api);
            }
            catch
            {
                apiDirectory.Dispose();
                throw;
            }
        }
    }
}
