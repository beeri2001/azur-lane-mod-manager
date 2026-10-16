using AzurLaneModManager.DesktopApp.Navigation;

namespace AzurLaneModManager.DesktopApp.Pages;

/// <summary>
/// The window's page: the <see cref="SidebarPage"/> on the left, and on the right the section the
/// <see cref="SectionNavigator"/> shows.
/// </summary>
public partial class ShellPage : FlyoutPage
{
    public ShellPage(SidebarPage sidebarPage, SectionNavigator sectionNavigator)
    {
        InitializeComponent();

        Flyout = sidebarPage;
        sectionNavigator.Attach(this);
    }
}
