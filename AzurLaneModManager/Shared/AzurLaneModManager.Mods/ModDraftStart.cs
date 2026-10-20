namespace AzurLaneModManager.Mods;

/// <summary>
/// What a client tells the Api to start a draft of a mod: the mod's metadata, and which files (and whether a preview) will
/// follow. The draft's id, chosen by the client, is sent with it, and is the id the mod gets when the draft is committed.
/// </summary>
public class ModDraftStart
{
    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public List<string> Authors { get; set; } = [];

    public string? Source { get; set; }

    public string Category { get; set; } = string.Empty;

    public string? SubCategory { get; set; }

    public string? CharacterOrShip { get; set; }

    public List<string> Tags { get; set; } = [];

    /// <summary>
    /// The game paths of the files that will be uploaded (see <see cref="ModFile.TargetPath"/>). The draft can only be
    /// committed when every one of them has arrived, and no other file is accepted.
    /// </summary>
    public List<string> FilePaths { get; set; } = [];

    /// <summary>
    /// Whether a preview image will be uploaded too.
    /// </summary>
    public bool HasPreviewImage { get; set; }

    /// <summary>
    /// Whether a card image (see <see cref="Mod.HasCardImage"/>) will be uploaded too; only with a preview. The new mod's
    /// preview is placed as <see cref="ModPreviewPlacement"/> places it by default, so the card image is the preview's
    /// middle.
    /// </summary>
    public bool HasCardImage { get; set; }
}
