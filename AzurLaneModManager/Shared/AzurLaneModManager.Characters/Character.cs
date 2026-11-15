namespace AzurLaneModManager.Characters;

/// <summary>
/// A character of the game that is not a ship, such as TB, Navi or the Explorer, as reference data, kept apart from the ships as the game keeps them.
/// It has many paintings (such as its stages and endings), which the game links to it, and outfits sold as a ship's skins are.
/// </summary>
public class Character
{
    /// <summary>
    /// The game's own group of the character's outfits, such as 990003 for the Explorer; no ship has it.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// The name on the English server, when the character is there.
    /// </summary>
    public string? EnglishName { get; set; }

    /// <summary>
    /// The name on the Japanese server, when the character is there.
    /// </summary>
    public string? JapaneseName { get; set; }

    /// <summary>
    /// The painting the game shows the character with first, one of its <see cref="Paintings"/>: the key its paintings go by together.
    /// </summary>
    public string MainPaintingKey { get; set; } = string.Empty;

    public List<CharacterPainting> Paintings { get; set; } = [];

    public List<CharacterOutfit> Outfits { get; set; } = [];
}
