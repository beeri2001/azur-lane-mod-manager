using AzurLaneModManager.MobileApp.ViewModels;

namespace AzurLaneModManager.MobileApp.Pages;

/// <summary>
/// The works of others the app uses, with their licences; opened from the settings.
/// </summary>
public partial class CreditsPage : ContentPage
{
    public CreditsPage(CreditsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
