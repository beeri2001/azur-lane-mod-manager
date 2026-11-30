using System.Text;
using AzurLaneModManager.Api.Ships;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.Events;
using AzurLaneModManager.Ships.Fetching;
using AzurLaneModManager.Ships;
using AzurLaneModManager.Ships.Data;
using AzurLaneModManager.Tests.Support.Bundles;
using AzurLaneModManager.Tests.Support.Catalogs;
using AzurLaneModManager.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.MobileApp.ModSync.Tests.Support;

/// <summary>
/// A <see cref="ShipSyncService"/> wired up the way the app does it, with the real Api running in-process over a temporary directory and the phone's ship catalog in another.
/// Requests pass through a <see cref="FaultInjectingHandler"/>, and discovery is faked.
/// Dispose to stop the Api and delete everything.
/// </summary>
internal sealed class ShipSyncFixture : IAsyncDisposable
{
    private readonly TemporaryDirectory _apiDirectory;
    private readonly ShipCatalogFixture _phoneCatalog;
    private readonly HttpClient _httpClient;

    private ShipSyncFixture(TemporaryDirectory apiDirectory, ApiTestHost api)
    {
        _apiDirectory = apiDirectory;
        Api = api;

        _phoneCatalog = new ShipCatalogFixture();
        _httpClient = api.CreateClient(Handler);
        Discovery = new FakeApiDiscovery { State = ApiDiscoveryState.Found, Api = new DiscoveredApi("Test Api", _httpClient.BaseAddress!) };
        EventBus = new EventBus(null, HandlerFailures.Add);
        ShipService = new ShipService(EventBus);
        ShipSyncService = new ShipSyncService(Discovery, PhoneCatalog, ShipService, EventBus, new FakeHttpClientFactory(_httpClient));
    }

    public ApiTestHost Api { get; }

    public FaultInjectingHandler Handler { get; } = new FaultInjectingHandler();

    public FakeApiDiscovery Discovery { get; }

    public EventBus EventBus { get; }

    public ShipService ShipService { get; }

    public ShipSyncService ShipSyncService { get; }

    /// <summary>
    /// What the event handlers threw; each test runs one sync at a time, so no lock is needed.
    /// </summary>
    public List<Exception> HandlerFailures { get; } = [];

    /// <summary>
    /// The phone's ship catalog.
    /// </summary>
    public ShipCatalogStore PhoneCatalog => _phoneCatalog.ShipCatalogStore;

    /// <summary>
    /// Give the Api the ship data <paramref name="version"/> with one ship of each of <paramref name="shipIds"/>, as if it had fetched it.
    /// </summary>
    public async Task SetShipsOnApiAsync(string version, params int[] shipIds)
    {
        using MemoryStream content = new MemoryStream(Encoding.UTF8.GetBytes(BuildJson(version, "Default", shipIds)));
        await Api.Services.GetRequiredService<ShipCatalogService>().ApplyAsync(content, TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Give the phone's ship catalog the ship data <paramref name="version"/> with one ship of each of <paramref name="shipIds"/>, as an earlier sync would have.
    /// </summary>
    public Task SetShipsOnPhoneAsync(string version, params int[] shipIds) =>
        SetShipsOnPhoneAsync(version, "Default", shipIds);

    /// <summary>
    /// Give the phone's ship catalog the ship data <paramref name="version"/> with one ship of each of <paramref name="shipIds"/>, each with a skin of the
    ///  <paramref name="kind"/>, as an earlier sync would have.
    /// </summary>
    public async Task SetShipsOnPhoneAsync(string version, string kind, params int[] shipIds)
    {
        using MemoryStream content = new MemoryStream(Encoding.UTF8.GetBytes(BuildJson(version, kind, shipIds)));
        ShipData data = await new ShipDataReader().ReadAsync(content, TestContext.Current.CancellationToken);
        await PhoneCatalog.ReplaceAsync(data, TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// The version and the ship ids the phone's ship catalog holds, as "version: id, id".
    /// </summary>
    public async Task<string> DescribePhoneShipsAsync()
    {
        ShipData data = await PhoneCatalog.GetDataAsync(TestContext.Current.CancellationToken);

        return $"{data.Version}: {string.Join(", ", data.Ships.Select(ship => ship.Id))}";
    }

    public async ValueTask DisposeAsync()
    {
        _httpClient.Dispose();
        Handler.Dispose();
        await Api.DisposeAsync();
        await _phoneCatalog.DisposeAsync();
        _apiDirectory.Dispose();
    }

    private static string BuildJson(string version, string kind, int[] shipIds)
    {
        IEnumerable<string> ships =
            from shipId in shipIds
            select $$"""{ "id": {{shipId}}, "englishName": "Ship {{shipId}}", "skins": [ { "id": {{shipId * 10}}, "paintingKey": "ship_{{shipId}}", "kind": "{{kind}}" } ] }""";

        return $$"""{ "version": "{{version}}", "ships": [ {{string.Join(", ", ships)}} ] }""";
    }

    /// <summary>
    /// Starts the fixture.
    /// </summary>
    public static class Factory
    {
        /// <summary>
        /// Start an Api without ships and a phone that has none, with discovery having found the Api.
        /// </summary>
        public static async Task<ShipSyncFixture> StartAsync()
        {
            TemporaryDirectory apiDirectory = new TemporaryDirectory();
            try
            {
                ApiTestHost api = await ApiTestHost.StartAsync(apiDirectory.Path);

                return new ShipSyncFixture(apiDirectory, api);
            }
            catch
            {
                apiDirectory.Dispose();
                throw;
            }
        }
    }
}
