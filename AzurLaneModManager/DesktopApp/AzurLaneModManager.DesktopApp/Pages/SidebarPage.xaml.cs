using AzurLaneModManager.DesktopApp.ViewModels;

namespace AzurLaneModManager.DesktopApp.Pages;

/// <summary>
/// The sidebar on the left of the window, showing the <see cref="SidebarViewModel"/>.
/// </summary>
public partial class SidebarPage : ContentPage
{
    public SidebarPage(SidebarViewModel viewModel)
    {
        InitializeComponent();

        BindingContext = viewModel;
    }
}
