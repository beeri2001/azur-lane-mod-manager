using AzurLaneModManager.MobileApp.ViewModels;

namespace AzurLaneModManager.MobileApp.Pages;

/// <summary>
/// The details of a mod, and what stopped it from being installed.
/// </summary>
public partial class ModDetailsPage : ContentPage
{
    public ModDetailsPage(ModDetailsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
