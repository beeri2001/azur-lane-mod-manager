using AzurLaneModManager.DesktopApp.ViewModels.Maintenance;


namespace AzurLaneModManager.DesktopApp.Pages.Maintenance;

/// <summary>
/// The library's storage and the leftover directories in the mod server's library, shown by the <see cref="LibraryMaintenanceViewModel"/>; opened from the
///  settings and from the home page.
/// Both are read again each time the page shows.
/// </summary>
public partial class LibraryMaintenancePage : ContentPage
{
    private readonly LibraryMaintenanceViewModel _viewModel;

    public LibraryMaintenancePage(LibraryMaintenanceViewModel viewModel)
    {
        _viewModel = viewModel;

        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        _viewModel.LoadCommand.Execute(null);
        _viewModel.ReadStorageCommand.Execute(null);
    }
}
