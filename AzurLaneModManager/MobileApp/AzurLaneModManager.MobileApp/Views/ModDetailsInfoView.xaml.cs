using AzurLaneModManager.MobileApp.ViewModels;

namespace AzurLaneModManager.MobileApp.Views;

/// <summary>
/// The cards of the mod details page: what stopped an install (with the offer to replace other mods), the description, and the authors, tags and game files.
/// Shows the <see cref="ModDetailsViewModel"/> of the page it is on.
/// </summary>
public partial class ModDetailsInfoView : ContentView
{
    public ModDetailsInfoView()
    {
        InitializeComponent();
    }
}
