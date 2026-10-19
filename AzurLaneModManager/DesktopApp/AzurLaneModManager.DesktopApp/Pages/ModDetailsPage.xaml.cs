using System.ComponentModel;
using AzurLaneModManager.DesktopApp.Navigation;
using AzurLaneModManager.DesktopApp.ViewModels;
using AzurLaneModManager.Ui.Animations;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.DesktopApp.Pages;

/// <summary>
/// A mod's details, opened from the library: the preview with the name on the left, what the catalog knows (to edit)
/// and the game files on the right. Left with unsaved changes, it asks first: by its back button, by Windows' arrow in
/// the title bar, and when the sidebar's library is chosen again (<see cref="ILeaveConfirmation"/>).
/// </summary>
public partial class ModDetailsPage : ContentPage, ILeaveConfirmation
{
    // The share of the page's width the image may use: from the left edge, where the sidebar is, to where the phone's
    // band ends held sideways, a little under the fields.
    private const double BandWidthShare = 0.66;

    private readonly ModDetailsViewModel _viewModel;
    private readonly Tween _previewFadeIn;
    private readonly Tween _previewHide;

    public ModDetailsPage(ModDetailsViewModel viewModel)
    {
        _viewModel = viewModel;

        InitializeComponent();
        BindingContext = _viewModel;

        _previewFadeIn = new Tween(PreviewImage)
            .OpacityTo(1)
            .Over(AppAnimations.ImageFade)
            .Ease(AppAnimations.Easing);
        _previewHide = new Tween(PreviewImage)
            .OpacityTo(0);

        // The page and its view model live as long as the app, so the subscriptions are never removed.
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        PreviewImage.PropertyChanged += OnPreviewImagePropertyChanged;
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

    private void OnRootGridSizeChanged(object? sender, EventArgs eventArgs) =>
        ShowBandForSize();

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName == nameof(ModDetailsViewModel.PreviewWidthPerHeight))
            ShowBandForSize();
    }

    // A new image is hidden until it has loaded, and then fades in.
    private void OnPreviewImagePropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName == Image.SourceProperty.PropertyName)
            _previewHide.Complete();
        else if (eventArgs.PropertyName == Image.IsLoadingProperty.PropertyName && !PreviewImage.IsLoading && PreviewImage.Source is not null)
            _previewFadeIn.Run();
    }

    // As the phone's details held sideways: the image is always as tall as the page. An upright image is shown whole, in
    // a frame as wide as its shape makes it at that height, at the band's left edge. An image too wide for the band
    // fills the band and loses its sides. A mod without a preview fills the band with its placeholder colour.
    private void ShowBandForSize()
    {
        double width = RootGrid.Width;
        double height = RootGrid.Height;
        if (width <= 0 || height <= 0)
            return;

        double bandWidth = width * BandWidthShare;
        double? widthPerHeight = _viewModel.PreviewWidthPerHeight;
        double frameWidth = widthPerHeight is double shape ? Math.Min(height * shape, bandWidth) : bandWidth;

        PreviewBand.WidthRequest = bandWidth;
        PreviewFrame.WidthRequest = frameWidth;
    }
}
