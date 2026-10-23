using System.Net;
using System.Text;
using AzurLaneModManager.Api.Ships;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests;
using AzurLaneModManager.Ships;
using AzurLaneModManager.Ships.Data;
using AzurLaneModManager.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Api.Tests.Ships;

public sealed class ShipsTests
{
    private static readonly Uri Address = new Uri("https://example.test/fetchable-resources/ships.json");

    private readonly FakeShipDataServer _server = new FakeShipDataServer();

    [Fact]
    public async Task ServesNoShipsBeforeAnyWereFetched()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);

        ShipData served = await GetShipsAsync(host);

        Assert.Equal(string.Empty, served.Version);
        Assert.Empty(served.Ships);
    }

    [Fact]
    public async Task FetchesTheShipsFromItsAddressAndServesThem()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        _server.Serve(BuildJson("2026-10-23", 30311, 40123));

        ShipDataRefreshOutcome outcome = await CreateService(host).RefreshAsync(TestContext.Current.CancellationToken);
        ShipData served = await GetShipsAsync(host);

        Assert.Equal(ShipDataRefreshOutcome.Replaced, outcome);
        Assert.Equal(Address, Assert.Single(_server.RequestedAddresses));
        Assert.Equal("2026-10-23", served.Version);
        Assert.Equal(new[] { 30311, 40123 }, served.Ships.Select(ship => ship.Id));
        ShipSkin skin = Assert.Single(served.Ships[0].Skins);
        Assert.Equal("ship_30311", skin.PaintingKey);
        Assert.Equal(ShipSkinKind.Default, skin.Kind);
        Assert.Equal(30311, skin.ShipId);
    }

    [Fact]
    public async Task ReplacesItsShipsWithAnotherVersion()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ShipCatalogService service = CreateService(host);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        _server.Serve(BuildJson("1", 1, 2));
        await service.RefreshAsync(cancellationToken);
        _server.Serve(BuildJson("2", 2, 3));

        ShipDataRefreshOutcome outcome = await service.RefreshAsync(cancellationToken);
        ShipData served = await GetShipsAsync(host);

        Assert.Equal(ShipDataRefreshOutcome.Replaced, outcome);
        Assert.Equal("2", served.Version);
        Assert.Equal(new[] { 2, 3 }, served.Ships.Select(ship => ship.Id));
    }

    [Fact]
    public async Task KeepsItsShipsWhenTheVersionIsTheSame()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ShipCatalogService service = CreateService(host);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        _server.Serve(BuildJson("1", 1));
        await service.RefreshAsync(cancellationToken);
        _server.Serve(BuildJson("1", 1, 2));

        ShipDataRefreshOutcome outcome = await service.RefreshAsync(cancellationToken);
        ShipData served = await GetShipsAsync(host);

        Assert.Equal(ShipDataRefreshOutcome.AlreadyCurrent, outcome);
        Assert.Equal(1, Assert.Single(served.Ships).Id);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task KeepsItsShipsWhenTheAddressAnswersWithAnError(HttpStatusCode statusCode)
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ShipCatalogService service = CreateService(host);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        _server.Serve(BuildJson("1", 1));
        await service.RefreshAsync(cancellationToken);
        _server.Fail(statusCode);

        ShipDataRefreshOutcome outcome = await service.RefreshAsync(cancellationToken);
        ShipData served = await GetShipsAsync(host);

        Assert.Equal(ShipDataRefreshOutcome.Unreachable, outcome);
        Assert.Equal("1", served.Version);
        Assert.Equal(1, Assert.Single(served.Ships).Id);
    }

    [Fact]
    public async Task KeepsItsShipsWhenTheAddressCannotBeReached()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ShipCatalogService service = CreateService(host);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        _server.Serve(BuildJson("1", 1));
        await service.RefreshAsync(cancellationToken);
        _server.BeUnreachable();

        ShipDataRefreshOutcome outcome = await service.RefreshAsync(cancellationToken);
        ShipData served = await GetShipsAsync(host);

        Assert.Equal(ShipDataRefreshOutcome.Unreachable, outcome);
        Assert.Equal(1, Assert.Single(served.Ships).Id);
    }

    [Fact]
    public async Task KeepsItsShipsWhenTheFetchedFileIsNotShipData()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        ShipCatalogService service = CreateService(host);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        _server.Serve(BuildJson("1", 1));
        await service.RefreshAsync(cancellationToken);
        _server.Serve("<html>not ship data</html>");

        ShipDataRefreshOutcome outcome = await service.RefreshAsync(cancellationToken);
        ShipData served = await GetShipsAsync(host);

        Assert.Equal(ShipDataRefreshOutcome.NotShipData, outcome);
        Assert.Equal(1, Assert.Single(served.Ships).Id);
    }

    private ShipCatalogService CreateService(ApiTestHost host)
    {
        ShipDataClient client = new ShipDataClient(new HttpClient(_server), new ShipDataReader());
        ShipDataSettings settings = new ShipDataSettings(Address, TimeSpan.FromHours(6));

        return new ShipCatalogService(host.Services.GetRequiredService<ShipCatalogStore>(), client, settings);
    }

    private static async Task<ShipData> GetShipsAsync(ApiTestHost host)
    {
        using HttpResponseMessage response = await host.SendAsync(new GetShipsRequest());

        return await ApiTestHost.ReadJsonAsync<ShipData>(response);
    }

    // Ship data with one default skin per ship, named after the ship's id.
    private static string BuildJson(string version, params int[] shipIds)
    {
        IEnumerable<string> ships =
            from shipId in shipIds
            select $$"""{ "id": {{shipId}}, "englishName": "Ship {{shipId}}", "skins": [ { "id": {{shipId * 10}}, "paintingKey": "ship_{{shipId}}", "kind": "Default" } ] }""";

        return $$"""{ "version": "{{version}}", "ships": [ {{string.Join(", ", ships)}} ] }""";
    }

    /// <summary>
    /// Stands in for GitHub: answers every request with what it was last told to, and records the addresses asked for.
    /// </summary>
    private sealed class FakeShipDataServer : HttpMessageHandler
    {
        private HttpStatusCode _statusCode = HttpStatusCode.NotFound;
        private string _body = string.Empty;
        private bool _isUnreachable;

        public List<Uri> RequestedAddresses { get; } = [];

        public void Serve(string body)
        {
            _statusCode = HttpStatusCode.OK;
            _body = body;
            _isUnreachable = false;
        }

        public void Fail(HttpStatusCode statusCode)
        {
            _statusCode = statusCode;
            _body = string.Empty;
            _isUnreachable = false;
        }

        public void BeUnreachable() =>
            _isUnreachable = true;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestedAddresses.Add(request.RequestUri!);
            if (_isUnreachable)
                throw new HttpRequestException("The test's server cannot be reached.");

            HttpResponseMessage response = new HttpResponseMessage(_statusCode)
            {
                Content = new StringContent(_body, Encoding.UTF8, "application/json")
            };

            return Task.FromResult(response);
        }
    }
}
