using AzurLaneModManager.DesktopApp.ViewModels;

namespace AzurLaneModManager.DesktopApp.Pages;

/// <summary>
/// A mod's details, read only, opened from the library: the preview with the name on the left, what the catalog knows
/// and the game files on the right.
/// </summary>
public partial class ModDetailsPage : ContentPage
{
    public ModDetailsPage(ModDetailsViewModel viewModel)
    {
        InitializeComponent();

        BindingContext = viewModel;
    }
}
