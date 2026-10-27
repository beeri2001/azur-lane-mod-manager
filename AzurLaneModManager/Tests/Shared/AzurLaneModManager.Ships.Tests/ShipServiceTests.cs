using AzurLaneModManager.Events;

namespace AzurLaneModManager.Ships.Tests;

public sealed class ShipServiceTests
{
    private readonly EventBus _eventBus = new EventBus(null, exception => throw exception);

    [Fact]
    public void StartsWithoutShips()
    {
        ShipService service = new ShipService(_eventBus);

        Assert.Empty(service.Index.Ships);
    }

    [Fact]
    public void ShowingShipsReplacesTheIndexAndTellsEveryone()
    {
        ShipService service = new ShipService(_eventBus);
        List<ShipIndex> announcedIndexes = [];
        using IDisposable subscription = _eventBus.Subscribe<ShipsChanged>(change => announcedIndexes.Add(change.Index));

        service.Show([new Ship { Id = 30311, EnglishName = "Takao" }]);

        Assert.Equal("Takao", service.Index.FindShip(30311)?.EnglishName);
        Assert.Equal(new[] { service.Index }, announcedIndexes);
    }
}
