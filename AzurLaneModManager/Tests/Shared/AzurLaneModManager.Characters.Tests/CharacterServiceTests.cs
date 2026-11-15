using AzurLaneModManager.Events;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Characters.Tests;

public sealed class CharacterServiceTests
{
    private readonly EventBus _eventBus = new EventBus(null, exception => throw exception);

    [Fact]
    public void StartsWithoutCharacters()
    {
        CharacterService service = new CharacterService(_eventBus);

        Assert.Empty(service.Index.Characters);
    }

    [Fact]
    public void ShowingCharactersReplacesTheIndexAndTellsEveryone()
    {
        CharacterService service = new CharacterService(_eventBus);
        List<CharacterIndex> announcedIndexes = [];
        using IDisposable subscription = _eventBus.Subscribe<CharactersChanged>(change => announcedIndexes.Add(change.Index));

        service.Show(TestCharacters.CreateCharacters());

        Assert.Equal("Explorer", service.Index.FindCharacter(TestCharacters.Explorer)?.EnglishName);
        Assert.Equal(new[] { service.Index }, announcedIndexes);
    }
}
