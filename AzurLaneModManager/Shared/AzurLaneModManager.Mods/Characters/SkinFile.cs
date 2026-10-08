namespace AzurLaneModManager.Mods.Characters;

/// <summary>
/// One of the game's own files that make up a skin.
/// </summary>
public class SkinFile
{
    public Guid Id { get; set; }

    public Guid CharacterSkinId { get; set; }

    /// <summary>
    /// Path of the file in the game, relative to the game's files root. Same shape as
    /// <see cref="Mods.ModFile.TargetPath"/>.
    /// </summary>
    public string TargetPath { get; set; } = string.Empty;
}
