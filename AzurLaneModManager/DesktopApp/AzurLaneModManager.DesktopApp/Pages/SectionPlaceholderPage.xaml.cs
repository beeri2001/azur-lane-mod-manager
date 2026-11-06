using AzurLaneModManager.DesktopApp.Navigation;
using AzurLaneModManager.DisplayedTexts;

namespace AzurLaneModManager.DesktopApp.Pages;

/// <summary>
/// Stands in for a section of the sidebar that is not built yet.
/// </summary>
public partial class SectionPlaceholderPage : ContentPage
{
    private static readonly IReadOnlyDictionary<DesktopSection, string> TitleBySection = new Dictionary<DesktopSection, string>
    {
        [DesktopSection.Home] = DisplayableText.Desktop.Home,
        [DesktopSection.ModLibrary] = DisplayableText.Desktop.ModLibrary,
        [DesktopSection.Import] = DisplayableText.Desktop.Import,
        [DesktopSection.Settings] = DisplayableText.Desktop.Settings
    };

    public SectionPlaceholderPage(DesktopSection section)
    {
        InitializeComponent();

        Title = TitleBySection[section];
        TitleLabel.Text = Title;
    }
}
