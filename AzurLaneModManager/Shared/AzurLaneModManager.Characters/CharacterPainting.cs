namespace AzurLaneModManager.Characters;

/// <summary>
/// One of a character's own paintings, such as a stage or an ending.
/// </summary>
public class CharacterPainting
{
    public int CharacterId { get; set; }

    /// <summary>
    /// The name the game's bundles use for this painting, such as "tansuozhe21_2"; unique over all characters' paintings and outfits.
    /// </summary>
    public string PaintingKey { get; set; } = string.Empty;
}
