using AzurLaneModManager.Mods.Drafts;

namespace AzurLaneModManager.Mods;

/// <summary>
/// What describes a mod, shared by <see cref="Mod"/> (a mod in the catalog) and <see cref="ModDraft"/> (a mod that is still being uploaded).
/// It is only a base for those two and is never stored or queried on its own, so a query for mods can never return a draft.
/// </summary>
public abstract class ModMetadata : ModDetails
{
    /// <summary>
    /// Identifies the mod.
    /// Never changes for the whole life of the mod, on any device.
    /// A draft has the id its mod will get.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// UTC.
    /// </summary>
    public DateTime ImportedAt { get; set; }
}
