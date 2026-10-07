namespace AzurLaneModManager.Core.Mods;

/// <summary>
/// A single importable mod: its metadata (see <see cref="ModMetadata"/>) and the game files it replaces.
/// </summary>
public class Mod : ModMetadata
{
    /// <summary>
    /// Whether a preview image exists. The image itself is fetched separately.
    /// </summary>
    public bool HasPreviewImage { get; set; }

    /// <summary>
    /// When the mod's metadata or files last changed (UTC). For display and ordering only, never compared across devices.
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
    /// What should be installed and what actually is, on the (single) phone.
    /// </summary>
    public ModInstallState? InstallState { get; set; }
}
