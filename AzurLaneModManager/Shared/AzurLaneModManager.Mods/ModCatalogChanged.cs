using AzurLaneModManager.Events;

namespace AzurLaneModManager.Mods;

/// <summary>
/// A sync just changed the local mod catalog.
/// Published once the catalog has been updated, before the sync's files are downloaded, since these changes already happened at that point regardless of how the
///  download goes.
/// </summary>
public sealed class ModCatalogChanged : AppEvent
{
    /// <summary>
    /// Mods the Api has that the local catalog did not.
    /// </summary>
    public IReadOnlyList<Mod> AddedMods { get; }

    /// <summary>
    /// Mods the local catalog already had, whose revision changed, and mods the Api no longer has that may still be in the game: they stay, marked as deleted on
    ///  the mod server (see <see cref="Install.ModInstallState.IsDeletedOnModServer"/>).
    /// </summary>
    public IReadOnlyList<Mod> ChangedMods { get; }

    /// <summary>
    /// Mods the Api no longer has, removed from the local catalog.
    /// </summary>
    public IReadOnlyList<Mod> RemovedMods { get; }

    public ModCatalogChanged(IReadOnlyList<Mod> addedMods, IReadOnlyList<Mod> changedMods, IReadOnlyList<Mod> removedMods)
    {
        AddedMods = addedMods;
        ChangedMods = changedMods;
        RemovedMods = removedMods;
    }
}
