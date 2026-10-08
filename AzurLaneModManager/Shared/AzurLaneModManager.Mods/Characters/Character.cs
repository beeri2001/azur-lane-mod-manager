namespace AzurLaneModManager.Mods.Characters;

/// <summary>
/// A ship, as reference data: which skins it has and which game files make them up.
/// </summary>
public class Character
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public List<CharacterSkin> Skins { get; set; } = [];
}
