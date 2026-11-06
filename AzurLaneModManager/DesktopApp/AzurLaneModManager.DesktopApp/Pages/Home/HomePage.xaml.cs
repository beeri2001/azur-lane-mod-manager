using AzurLaneModManager.DesktopApp.ViewModels.Home;


namespace AzurLaneModManager.DesktopApp.Pages.Home;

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
