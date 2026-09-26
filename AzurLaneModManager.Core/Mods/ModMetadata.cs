namespace AzurLaneModManager.Core.Mods;

/// <summary>
/// What describes a mod, shared by <see cref="Mod"/> (a mod in the catalog) and <see cref="ModDraft"/> (a mod that is still
/// being uploaded). It is only a base for those two and is never stored or queried on its own, so a query for mods can never
/// return a draft.
/// </summary>
public abstract class ModMetadata
{
    /// <summary>
    /// Identifies the mod. Never changes for the whole life of the mod, on any device. A draft has the id its mod will get.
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
}
