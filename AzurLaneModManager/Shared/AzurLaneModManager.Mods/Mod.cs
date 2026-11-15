using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods.Install;
using AzurLaneModManager.Mods.Previews;

namespace AzurLaneModManager.Mods;

/// <summary>
/// A single importable mod: its metadata (see <see cref="ModMetadata"/>) and the game files it replaces.
/// </summary>
public class Mod : ModMetadata
{
    /// <summary>
    /// Whether a preview image exists.
    /// The image itself is fetched separately.
    /// </summary>
    public bool HasPreviewImage { get; set; }

    /// <summary>
    /// Whether a card image exists: the card's part of the preview (see <see cref="PreviewPlacement"/>) as a small square image of its own, which the library's cards
    ///  show instead of the whole preview.
    /// Fetched separately, like the preview.
    /// Only a mod with a preview has one.
    /// </summary>
    public bool HasCardImage { get; set; }

    /// <summary>
    /// How the preview is placed on the card and the details page.
    /// </summary>
    public ModPreviewPlacement PreviewPlacement { get; set; } = new ModPreviewPlacement();

    /// <summary>
    /// When the mod's metadata or files last changed (UTC).
    /// For display and ordering only, never compared across devices.
    /// </summary>
    public DateTime LastChangedAt { get; set; }

    /// <summary>
    /// Counter the Api bumps on every change to the mod's metadata or files, used to detect conflicts.
    /// </summary>
    public long Revision { get; set; }

    /// <summary>
    /// The files this mod replaces in the game.
    /// </summary>
    public List<ModFile> Files { get; set; } = [];

    /// <summary>
    /// The files that came with the mod but are never installed.
    /// </summary>
    public List<ModUnusedFile> UnusedFiles { get; set; } = [];

    /// <summary>
    /// What should be installed and what actually is, on the (single) phone.
    /// </summary>
    public ModInstallState? InstallState { get; set; }
}
