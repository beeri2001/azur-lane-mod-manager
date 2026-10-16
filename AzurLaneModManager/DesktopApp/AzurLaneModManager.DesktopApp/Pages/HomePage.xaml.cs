using AzurLaneModManager.DesktopApp.ViewModels;

namespace AzurLaneModManager.DesktopApp.Pages;

/// <summary>
/// The home page, the first section of the window, showing the <see cref="HomeViewModel"/>.
/// </summary>
public partial class HomePage : ContentPage
{
    public HomePage(HomeViewModel viewModel)
    {
        InitializeComponent();

        BindingContext = viewModel;
    }
}
