using AzurLaneModManager.Events;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.DesktopApp.ModEditing.Events;

/// <summary>
/// Several mods were changed at once (<see cref="ModEditService.AddTagAsync"/>): the mod server's library holds
/// <see cref="Mods"/> as they are now.
/// </summary>
public sealed class ModsEdited : AppEvent
{
    public IReadOnlyList<Mod> Mods { get; }

    public ModsEdited(IReadOnlyList<Mod> mods)
    {
        Mods = mods;
    }
}
