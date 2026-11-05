using AzurLaneModManager.Mods.MetadataFiles;
using AzurLaneModManager.Mods.Previews;

namespace AzurLaneModManager.Mods.Drafts;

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

    /// <summary>
    /// See <see cref="ModMetadata.ShipIds"/>.
    /// </summary>
    public List<int> ShipIds { get; set; } = [];

    public List<string> Tags { get; set; } = [];

    /// <summary>
    /// The game paths of the files that will be uploaded (see <see cref="ModFile.TargetPath"/>). The draft can only be
    /// committed when every one of them has arrived, and no other file is accepted.
    /// </summary>
    public List<string> FilePaths { get; set; } = [];

    /// <summary>
    /// The paths of the unused files that will be uploaded (see <see cref="ModUnusedFile.Path"/>). As with the files, the
    /// draft can only be committed when every one of them has arrived, and no other is accepted.
    /// </summary>
    public List<string> UnusedFilePaths { get; set; } = [];

    /// <summary>
    /// Whether a preview image will be uploaded too.
    /// </summary>
    public bool HasPreviewImage { get; set; }

    /// <summary>
    /// Whether a card image (see <see cref="Mod.HasCardImage"/>) will be uploaded too; only with a preview. It is the
    /// preview's part that <see cref="PreviewPlacement"/> puts on the card.
    /// </summary>
    public bool HasCardImage { get; set; }

    /// <summary>
    /// How the new mod's preview is placed; by default in the middle, as a mod the importer found gets it. A mod imported
    /// from the suite's own format (<see cref="ModMetadataFile"/>) brings its own.
    /// </summary>
    public ModPreviewPlacement PreviewPlacement { get; set; } = new ModPreviewPlacement();
}
