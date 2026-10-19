using AzurLaneModManager.Events;

namespace AzurLaneModManager.DesktopApp.ModEditing;

/// <summary>
/// A mod was deleted (<see cref="ModEditService.DeleteAsync"/>): the mod server's library no longer holds the mod with
/// <see cref="ModId"/>.
/// </summary>
public sealed class ModDeleted : AppEvent
{
    public Guid ModId { get; }

    public ModDeleted(Guid modId)
    {
        ModId = modId;
    }
}
