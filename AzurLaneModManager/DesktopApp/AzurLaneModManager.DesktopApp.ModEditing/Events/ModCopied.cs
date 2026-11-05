using AzurLaneModManager.Events;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.DesktopApp.ModEditing.Events;

/// <summary>
/// A mod was saved as a new mod (<see cref="ModEditService.SaveAsNewAsync"/>): the mod server's library holds
/// <see cref="Mod"/>, the copy, next to the mod it was copied from.
/// </summary>
public sealed class ModCopied : AppEvent
{
    public Mod Mod { get; }

    public ModCopied(Mod mod)
    {
        Mod = mod;
    }
}
