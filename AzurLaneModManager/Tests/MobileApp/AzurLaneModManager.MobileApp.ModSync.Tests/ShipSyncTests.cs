using AzurLaneModManager.ApiContract.Requests.Ships;
using AzurLaneModManager.ApiSearch;
using AzurLaneModManager.MobileApp.ModSync.Tests.Support;
using AzurLaneModManager.Ships;

namespace AzurLaneModManager.MobileApp.ModSync.Tests;

public sealed class ShipSyncTests
{
    [Fact]
    public async Task CopiesTheApisShipsToThePhoneAndShowsThem()
    {
        await using ShipSyncFixture fixture = await ShipSyncFixture.Factory.StartAsync();
        await fixture.SetShipsOnApiAsync("1", 30311, 40123);

        await fixture.ShipSyncService.SyncAsync();

        Assert.Equal("1: 30311, 40123", await fixture.DescribePhoneShipsAsync());
        Assert.Equal(new[] { 30311, 40123 }, fixture.ShipService.Index.Ships.Select(ship => ship.Id));
        Assert.Equal(30311, fixture.ShipService.Index.FindSkin("ship_30311")?.ShipId);
    }

    [Fact]
    public async Task ReplacesThePhonesShipsWithAnotherVersion()
    {
        await using ShipSyncFixture fixture = await ShipSyncFixture.Factory.StartAsync();
        await fixture.SetShipsOnPhoneAsync("1", 1, 2);
        await fixture.SetShipsOnApiAsync("2", 2, 3);

        await fixture.ShipSyncService.SyncAsync();

        Assert.Equal("2: 2, 3", await fixture.DescribePhoneShipsAsync());
        Assert.Equal(new[] { 2, 3 }, fixture.ShipService.Index.Ships.Select(ship => ship.Id));
    }

    // The Api reads a copy with unknown values again after an update, so the phone copies it again too.
    [Fact]
    public async Task CopiesTheApisShipsAgainOfTheSameVersionWhenThePhonesCopyHadUnknownValues()
    {
        await using ShipSyncFixture fixture = await ShipSyncFixture.Factory.StartAsync();
        await fixture.SetShipsOnPhoneAsync("1", "SomeNewKind", 1);
        await fixture.SetShipsOnApiAsync("1", 1, 2);

        await fixture.ShipSyncService.SyncAsync();
        IReadOnlyList<Ship> phoneShips = await fixture.PhoneCatalog.GetShipsAsync(TestContext.Current.CancellationToken);

        Assert.Equal("1: 1, 2", await fixture.DescribePhoneShipsAsync());
        Assert.Equal(ShipSkinKind.Default, phoneShips[0].Skins[0].Kind);
        Assert.Equal(new[] { 1, 2 }, fixture.ShipService.Index.Ships.Select(ship => ship.Id));
    }

    [Fact]
    public async Task KeepsThePhonesShipsOfTheSameVersionWithoutUnknownValues()
    {
        await using ShipSyncFixture fixture = await ShipSyncFixture.Factory.StartAsync();
        await fixture.SetShipsOnPhoneAsync("1", 1);
        await fixture.SetShipsOnApiAsync("1", 1, 2);

        await fixture.ShipSyncService.SyncAsync();

        Assert.Equal("1: 1", await fixture.DescribePhoneShipsAsync());
    }

    [Fact]
    public async Task KeepsThePhonesShipsWhenTheApiHasNone()
    {
        await using ShipSyncFixture fixture = await ShipSyncFixture.Factory.StartAsync();
        await fixture.SetShipsOnPhoneAsync("1", 1, 2);

        await fixture.ShipSyncService.SyncAsync();

        Assert.Equal("1: 1, 2", await fixture.DescribePhoneShipsAsync());
    }

    [Theory]
    [InlineData(ConnectionFailurePlatform.Windows)]
    [InlineData(ConnectionFailurePlatform.Android)]
    public async Task KeepsThePhonesShipsWhenTheApiCannotBeReached(ConnectionFailurePlatform platform)
    {
        await using ShipSyncFixture fixture = await ShipSyncFixture.Factory.StartAsync();
        await fixture.SetShipsOnPhoneAsync("1", 1, 2);
        await fixture.SetShipsOnApiAsync("2", 3);
        fixture.Handler.MakeUnreachable(new GetShipsRequest(), platform);

        await fixture.ShipSyncService.SyncAsync();

        Assert.Equal("1: 1, 2", await fixture.DescribePhoneShipsAsync());
    }

    [Fact]
    public async Task KeepsThePhonesShipsWhenTheAnswerIsNotShipData()
    {
        await using ShipSyncFixture fixture = await ShipSyncFixture.Factory.StartAsync();
        await fixture.SetShipsOnPhoneAsync("1", 1, 2);
        await fixture.SetShipsOnApiAsync("2", 3);
        fixture.Handler.CorruptContent(new GetShipsRequest());

        await fixture.ShipSyncService.SyncAsync();

        Assert.Equal("1: 1, 2", await fixture.DescribePhoneShipsAsync());
    }

    [Fact]
    public async Task LoadingShowsTheShipsThePhoneKept()
    {
        await using ShipSyncFixture fixture = await ShipSyncFixture.Factory.StartAsync();
        await fixture.SetShipsOnPhoneAsync("1", 1, 2);

        await fixture.ShipSyncService.LoadAsync();

        Assert.Equal(new[] { 1, 2 }, fixture.ShipService.Index.Ships.Select(ship => ship.Id));
        Assert.Empty(fixture.Handler.RequestedPaths);
    }

    [Fact]
    public async Task SyncsWhenTheApiIsFound()
    {
        await using ShipSyncFixture fixture = await ShipSyncFixture.Factory.StartAsync();
        await fixture.SetShipsOnApiAsync("1", 30311);
        TaskCompletionSource<ShipIndex> shown = new TaskCompletionSource<ShipIndex>(TaskCreationOptions.RunContinuationsAsynchronously);
        using IDisposable subscription = fixture.EventBus.Subscribe<ShipsChanged>(change => shown.TrySetResult(change.Index));

        fixture.EventBus.Publish(new ApiDiscoveryStateChanged(ApiDiscoveryState.Found, fixture.Discovery.Api));
        ShipIndex index = await shown.Task.WaitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(30311, Assert.Single(index.Ships).Id);
        Assert.Empty(fixture.HandlerFailures);
    }
}
