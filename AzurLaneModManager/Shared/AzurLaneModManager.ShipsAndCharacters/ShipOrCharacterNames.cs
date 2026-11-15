namespace AzurLaneModManager.ShipsAndCharacters;

/// <summary>
/// The names of a ship or a character that is not a ship, as the game shows them on its servers (<see cref="ShipAndCharacterIndex.FindNames"/>).
/// </summary>
public sealed class ShipOrCharacterNames
{
    /// <summary>
    /// The name on the English server; null when it is not there.
    /// </summary>
    public string? EnglishName { get; }

    /// <summary>
    /// The name on the Japanese server; null when it is not there.
    /// </summary>
    public string? JapaneseName { get; }

    public ShipOrCharacterNames(string? englishName, string? japaneseName)
    {
        EnglishName = englishName;
        JapaneseName = japaneseName;
    }
}
