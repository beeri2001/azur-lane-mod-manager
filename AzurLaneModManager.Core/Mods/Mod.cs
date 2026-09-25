namespace AzurLaneModManager.Core.Mods;

/// <summary>
/// A single importable mod: its metadata and the game files it replaces.
/// </summary>
public class Mod
{
    /// <summary>
    /// Identifies the mod. Never changes for the whole life of the mod, on any device.
    /// </summary>
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Everyone credited for the mod (creator, porter, ...).
    /// </summary>
    public List<string> Authors { get; set; } = [];

    /// <summary>
    /// Where the mod came from, for example a Discord message link. Attribution only.
    /// </summary>
    public string? Source { get; set; }

    /// <summary>
    /// Whether a preview image exists. The image itself is fetched separately.
    /// </summary>
    public bool HasPreviewImage { get; set; }

    /// <summary>
    /// The kind of mod, free-form: "skin", "loading-screen" or "login-screen". Has no bearing on where files are written.
    /// </summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// A finer split of the category, free-form. For a skin: "live2d", "dynamic" or "static". Null when the category
    /// has no finer split.
    /// </summary>
    public string? SubCategory { get; set; }

    /// <summary>
    /// The ship this mod is for, when it is a skin mod.
    /// </summary>
    public string? CharacterOrShip { get; set; }

    public List<string> Tags { get; set; } = [];

    /// <summary>
    /// UTC.
    /// </summary>
    public DateTime ImportedAt { get; set; }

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
