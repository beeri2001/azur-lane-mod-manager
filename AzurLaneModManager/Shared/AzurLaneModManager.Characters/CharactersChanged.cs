using AzurLaneModManager.Events;

namespace AzurLaneModManager.Characters;

/// <summary>
/// The app knows another version of the game's characters that are not ships (<see cref="CharacterService.Show"/>).
/// </summary>
public sealed class CharactersChanged : AppEvent
{
    public CharacterIndex Index { get; }

    public CharactersChanged(CharacterIndex index)
    {
        Index = index;
    }
}
