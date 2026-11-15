using AzurLaneModManager.Events;

namespace AzurLaneModManager.Characters;

/// <summary>
/// The characters that are not ships an app knows at the moment, as a <see cref="CharacterIndex"/>; none until the app has some to show.
/// Each app fills it from where it gets its characters (the desktop app from the mod server, the phone from its own copy).
/// </summary>
public sealed class CharacterService
{
    private readonly IEventBus _eventBus;
    private volatile CharacterIndex _index = new CharacterIndex([]);

    public CharacterService(IEventBus eventBus)
    {
        _eventBus = eventBus;
    }

    public CharacterIndex Index => _index;

    /// <summary>
    /// Know <paramref name="characters"/> from now on, instead of the characters known before, and publish <see cref="CharactersChanged"/>.
    /// </summary>
    public void Show(IEnumerable<Character> characters)
    {
        CharacterIndex index = new CharacterIndex(characters);
        _index = index;
        _eventBus.Publish(new CharactersChanged(index));
    }
}
