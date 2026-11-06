namespace AzurLaneModManager.DesktopApp.Navigation;

/// <summary>
/// A page that can hold changes the user has not saved yet (a mod's details being edited): asked before it is left for its section's first page
///  (<see cref="SectionNavigator"/>).
/// </summary>
public interface ILeaveConfirmation
{
    /// <summary>
    /// Whether the page may be left: true when it holds no unsaved changes, or the user chose to discard them.
    /// </summary>
    Task<bool> ConfirmLeaveAsync();
}
