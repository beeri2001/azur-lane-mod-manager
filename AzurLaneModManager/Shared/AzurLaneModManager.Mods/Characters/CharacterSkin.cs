namespace AzurLaneModManager.Mods.Characters;

/// <summary>
/// One look of a ship. The default look is a skin too, named "Default".
/// </summary>
public class CharacterSkin
{
    public Guid Id { get; set; }

    public Guid CharacterId { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The game's own files that make up this skin.
    /// </summary>
    public List<SkinFile> Files { get; set; } = [];
}
