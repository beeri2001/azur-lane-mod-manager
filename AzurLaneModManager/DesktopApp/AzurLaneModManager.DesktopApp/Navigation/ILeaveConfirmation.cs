namespace AzurLaneModManager.DesktopApp.Navigation;

/// <summary>
/// A page that can hold changes the user has not saved yet (a mod's details being edited): asked before it is left for its section's first page
///  (<see cref="SectionNavigator"/>), and looked at before the window closes (<see cref="CloseConfirmation"/>).
/// </summary>
public interface ILeaveConfirmation
{
    /// <summary>
    /// What would be lost with the page, as a sentence for the user; null when nothing would.
    /// </summary>
    string? UnsavedChanges { get; }

    /// <summary>
    /// Whether the page may be left: true when it holds no unsaved changes, or the user chose to discard them.
    /// </summary>
    Task<bool> ConfirmLeaveAsync();
}
