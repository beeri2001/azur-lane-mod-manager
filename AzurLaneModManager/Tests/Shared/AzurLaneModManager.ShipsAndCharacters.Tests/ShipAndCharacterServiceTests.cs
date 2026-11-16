using AzurLaneModManager.Characters;
using AzurLaneModManager.Events;
using AzurLaneModManager.Ships;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.ShipsAndCharacters.Tests;

public sealed class ShipAndCharacterServiceTests
{
    private readonly EventBus _eventBus = new EventBus(null, exception => throw exception);
    private readonly ShipService _shipService;
    private readonly CharacterService _characterService;

    public ShipAndCharacterServiceTests()
    {
        _shipService = new ShipService(_eventBus);
        _characterService = new CharacterService(_eventBus);
    }

    [Fact]
    public void StartsWithWhatBothServicesKnow()
    {
        _shipService.Show(TestShips.Index.Ships);

        ShipAndCharacterService service = new ShipAndCharacterService(_shipService, _characterService, _eventBus);

        Assert.Same(_shipService.Index, service.Index.Ships);
        Assert.Same(_characterService.Index, service.Index.Characters);
    }

    [Fact]
    public void ShowingShipsKeepsTheCharactersAndTellsEveryone()
    {
        ShipAndCharacterService service = new ShipAndCharacterService(_shipService, _characterService, _eventBus);
        _characterService.Show(TestCharacters.CreateCharacters());
        List<ShipAndCharacterIndex> announcedIndexes = [];
        using IDisposable subscription = _eventBus.Subscribe<ShipsAndCharactersChanged>(change => announcedIndexes.Add(change.Index));

        _shipService.Show(TestShips.Index.Ships);

        Assert.Equal("Takao", service.Index.FindName(TestShips.Takao));
        Assert.Equal("Explorer", service.Index.FindName(TestCharacters.Explorer));
        Assert.Equal(new[] { service.Index }, announcedIndexes);
    }

    [Fact]
    public void ShowingCharactersKeepsTheShipsAndTellsEveryone()
    {
        ShipAndCharacterService service = new ShipAndCharacterService(_shipService, _characterService, _eventBus);
        _shipService.Show(TestShips.Index.Ships);
        List<ShipAndCharacterIndex> announcedIndexes = [];
        using IDisposable subscription = _eventBus.Subscribe<ShipsAndCharactersChanged>(change => announcedIndexes.Add(change.Index));

        _characterService.Show(TestCharacters.CreateCharacters());

        Assert.Equal("Takao", service.Index.FindName(TestShips.Takao));
        Assert.Equal("Explorer", service.Index.FindName(TestCharacters.Explorer));
        Assert.Equal(new[] { service.Index }, announcedIndexes);
    }
}
