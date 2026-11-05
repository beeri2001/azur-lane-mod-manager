using AzurLaneModManager.Mods.Previews;

namespace AzurLaneModManager.Mods.Edits;

/// <summary>
/// What a client tells the Api to start editing a mod: the mod as it should be afterwards. All of its metadata is sent,
/// changed or not; its files are the ones it keeps as they are plus the ones that get new content, and every file of the
/// mod that is in neither list is removed.
/// </summary>
public class ModEditStart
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
    /// The game paths of the mod's files that stay as they are (see <see cref="ModFile.TargetPath"/>).
    /// </summary>
    public List<string> KeptFilePaths { get; set; } = [];

    /// <summary>
    /// The game paths of the files that will be uploaded for the edit: a path the mod already has gets new content, any
    /// other path is a file the mod gains. The edit can only be committed when every one of them has arrived.
    /// </summary>
    public List<string> UploadedFilePaths { get; set; } = [];

    /// <summary>
    /// The paths of the mod's unused files that the edit removes (see <see cref="ModUnusedFile.Path"/>). Unlike its files,
    /// a mod's unused files that the edit does not name stay as they are.
    /// </summary>
    public List<string> RemovedUnusedFilePaths { get; set; } = [];

    /// <summary>
    /// The paths of the unused files that will be uploaded for the edit: a path the mod already has gets new content, any
    /// other path is an unused file the mod gains. The edit can only be committed when every one of them has arrived.
    /// </summary>
    public List<string> UploadedUnusedFilePaths { get; set; } = [];

    public ModPreviewChange PreviewChange { get; set; } = ModPreviewChange.Keep;

    /// <summary>
    /// What the edit does with the card image (see <see cref="Mod.HasCardImage"/>). A card image belongs to its preview:
    /// one that is kept while the preview is replaced or removed is removed with it, and a new one needs the mod to have a
    /// preview after the edit.
    /// </summary>
    public ModPreviewChange CardImageChange { get; set; } = ModPreviewChange.Keep;

    /// <summary>
    /// How the preview is placed after the edit; sent changed or not, as the metadata is.
    /// </summary>
    public ModPreviewPlacement PreviewPlacement { get; set; } = new ModPreviewPlacement();
}
