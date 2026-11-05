using AzurLaneModManager.Events;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.DesktopApp.ModEditing.Events;

/// <summary>
/// An edit of a mod was saved (<see cref="ModEditService"/>): the mod server's library holds <see cref="Mod"/> as it is
/// now.
/// </summary>
public sealed class ModEdited : AppEvent
{
    public Mod Mod { get; }

    public ModEdited(Mod mod)
    {
        Mod = mod;
    }
}
