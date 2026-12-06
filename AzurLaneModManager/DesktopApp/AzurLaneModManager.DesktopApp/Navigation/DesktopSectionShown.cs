using AzurLaneModManager.Events;

namespace AzurLaneModManager.DesktopApp.Navigation;

/// <summary>
/// The window switched to another section of the sidebar (<see cref="SectionNavigator.CurrentSection"/>).
/// </summary>
public sealed class DesktopSectionShown : AppEvent
{
    public DesktopSection Section { get; }

    public DesktopSectionShown(DesktopSection section)
    {
        Section = section;
    }
}
