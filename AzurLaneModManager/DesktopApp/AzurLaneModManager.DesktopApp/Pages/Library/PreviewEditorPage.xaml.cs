using System.ComponentModel;
using AzurLaneModManager.DesktopApp.Navigation;
using AzurLaneModManager.DesktopApp.ViewModels.Library;

namespace AzurLaneModManager.DesktopApp.Pages.Library;

/// <summary>
/// The preview editor, opened from a mod's details page.
/// Left with a placement not saved, it asks first: by its back button, and when the sidebar's library is chosen again (<see cref="ILeaveConfirmation"/>).
/// </summary>
public partial class PreviewEditorPage : ContentPage, ILeaveConfirmation
{
    // The Android app's fades over the band's edges are 40 and 64 wide; a 20:9 phone held sideways shows a page about 900 wide, of which the band is 56%.
    private const double LeftFadePerBandWidth = 40.0 / (900 * 0.56);
    private const double RightFadePerBandWidth = 64.0 / (900 * 0.56);

    private readonly PreviewEditorViewModel _viewModel;

    public PreviewEditorPage(PreviewEditorViewModel viewModel)
    {
        _viewModel = viewModel;

        InitializeComponent();
        BindingContext = _viewModel;

        // The page and its view model live as long as the app, so the subscription is never removed.
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    public string? UnsavedChanges => _viewModel.UnsavedChanges;

    public Task<bool> ConfirmLeaveAsync() =>
        _viewModel.ConfirmLeaveAsync();

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName == nameof(PreviewEditorViewModel.PreviewWidthPerHeight))
            ShowSidewaysFrames();
    }

    private void OnSidewaysBandSizeChanged(object? sender, EventArgs eventArgs) =>
        ShowSidewaysFrames();

    // The Landscape frame and its small version in the result.
    private void ShowSidewaysFrames()
    {
        ShowSidewaysFrame(SidewaysBand, SidewaysFrame, SidewaysLeftFade, SidewaysRightFade);
        ShowSidewaysFrame(SmallSidewaysBand, SmallSidewaysFrame, SmallSidewaysLeftFade, SmallSidewaysRightFade);
    }

    // In landscape, the details page shows the image as tall as the page, as wide as its shape makes that within its band, its edges fading into the page.
    private void ShowSidewaysFrame(Grid band, Grid frame, BoxView leftFade, BoxView rightFade)
    {
        double bandWidth = band.Width;
        double height = band.Height;
        if (bandWidth <= 0 || height <= 0)
            return;

        frame.WidthRequest = Math.Min(height * _viewModel.PreviewWidthPerHeight, bandWidth);
        leftFade.WidthRequest = bandWidth * LeftFadePerBandWidth;
        rightFade.WidthRequest = bandWidth * RightFadePerBandWidth;
    }
}
