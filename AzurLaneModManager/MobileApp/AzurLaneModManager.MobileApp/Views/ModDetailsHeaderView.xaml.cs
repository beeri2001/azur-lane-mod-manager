using AzurLaneModManager.MobileApp.ViewModels;

namespace AzurLaneModManager.MobileApp.Views;

/// <summary>
/// The head of the mod details page: the mod's name, the line under it, and its state with the button that installs or
/// uninstalls it. Shows the <see cref="ModDetailsViewModel"/> of the page it is on.
/// </summary>
public partial class ModDetailsHeaderView : ContentView
{
    public ModDetailsHeaderView()
    {
        InitializeComponent();
    }
}
