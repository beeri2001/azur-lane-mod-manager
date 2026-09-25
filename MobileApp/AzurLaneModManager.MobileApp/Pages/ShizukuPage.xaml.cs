using AzurLaneModManager.MobileApp.ViewModels;

namespace AzurLaneModManager.MobileApp.Pages;

/// <summary>
/// The single place for everything Shizuku: shows where the connection stands and offers the action for it.
/// </summary>
public partial class ShizukuPage : ContentPage
{
    public ShizukuPage(ShizukuViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
