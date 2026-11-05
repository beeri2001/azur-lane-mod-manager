using AzurLaneModManager.Events;

namespace AzurLaneModManager.DesktopApp.ModEditing.Events;

/// <summary>
/// One or more mods were deleted (<see cref="ModEditService"/>): the mod server's library no longer holds the mods with
/// <see cref="ModIds"/>.
/// </summary>
public sealed class ModsDeleted : AppEvent
{
    public IReadOnlyList<Guid> ModIds { get; }

    public ModsDeleted(IReadOnlyList<Guid> modIds)
    {
        ModIds = modIds;
    }
}
