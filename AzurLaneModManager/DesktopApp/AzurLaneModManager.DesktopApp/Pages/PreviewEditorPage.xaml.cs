using System.ComponentModel;
using AzurLaneModManager.DesktopApp.Navigation;
using AzurLaneModManager.DesktopApp.ViewModels;

namespace AzurLaneModManager.DesktopApp.Pages;

/// <summary>
/// The preview editor, opened from a mod's details page. Left with a placement not saved, it asks first: by its back
/// button, by Windows' arrow in the title bar, and when the sidebar's library is chosen again
/// (<see cref="ILeaveConfirmation"/>).
/// </summary>
public partial class PreviewEditorPage : ContentPage, ILeaveConfirmation
{
    private readonly PreviewEditorViewModel _viewModel;

    public PreviewEditorPage(PreviewEditorViewModel viewModel)
    {
        _viewModel = viewModel;

        InitializeComponent();
        BindingContext = _viewModel;

        // The page and its view model live as long as the app, so the subscription is never removed.
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    public Task<bool> ConfirmLeaveAsync() =>
        _viewModel.ConfirmLeaveAsync();

    // Windows' arrow in the title bar goes back the way the page's own back button does, asking first with changes.
    protected override bool OnBackButtonPressed()
    {
        if (_viewModel.BackCommand.CanExecute(null))
            _viewModel.BackCommand.Execute(null);

        return true;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName == nameof(PreviewEditorViewModel.PreviewWidthPerHeight))
            ShowSidewaysFrame();
    }

    private void OnSidewaysBandSizeChanged(object? sender, EventArgs eventArgs) =>
        ShowSidewaysFrame();

    // Sideways, the details page shows the image as tall as the page, as wide as its shape makes that within its band.
    private void ShowSidewaysFrame()
    {
        double bandWidth = SidewaysBand.Width;
        double height = SidewaysBand.Height;
        if (bandWidth <= 0 || height <= 0)
            return;

        SidewaysFrame.WidthRequest = Math.Min(height * _viewModel.PreviewWidthPerHeight, bandWidth);
    }
}
