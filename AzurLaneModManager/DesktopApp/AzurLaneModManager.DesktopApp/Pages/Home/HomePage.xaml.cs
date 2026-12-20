using AzurLaneModManager.DesktopApp.ViewModels.Home;


namespace AzurLaneModManager.DesktopApp.Pages.Home;

/// <summary>
/// The home page, the first section of the window, showing the <see cref="HomeViewModel"/>.
/// Once it first shows, a dialog can open, so it then reports an update that did not go through.
/// </summary>
public partial class HomePage : ContentPage
{
    private readonly HomeViewModel _viewModel;

    public HomePage(HomeViewModel viewModel)
    {
        _viewModel = viewModel;

        InitializeComponent();

        BindingContext = viewModel;
        Loaded += OnFirstLoaded;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        _viewModel.AppearingCommand.Execute(null);
    }

    private void OnFirstLoaded(object? sender, EventArgs eventArgs)
    {
        Loaded -= OnFirstLoaded;
        _viewModel.ReportFinishedUpdateCommand.Execute(null);
    }
}
