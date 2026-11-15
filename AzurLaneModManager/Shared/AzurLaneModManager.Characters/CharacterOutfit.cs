namespace AzurLaneModManager.Characters;

/// <summary>
/// An outfit of a character, sold as a ship's skin is, such as the Explorer's "Closeness on a Holiday".
/// </summary>
public class CharacterOutfit
{
    public int CharacterId { get; set; }

    /// <summary>
    /// The name the game's bundles use for this outfit, such as "tansuozhe_2"; unique over all characters' paintings and outfits.
    /// </summary>
    public string PaintingKey { get; set; } = string.Empty;

    /// <summary>
    /// The name on the English server, when the outfit is there.
    /// </summary>
    public string? EnglishName { get; set; }

    /// <summary>
    /// The name on the Japanese server, when the outfit is there.
    /// </summary>
    public string? JapaneseName { get; set; }
}
