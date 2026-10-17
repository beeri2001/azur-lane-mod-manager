using System.ComponentModel;
using AzurLaneModManager.DesktopApp.ViewModels;
using AzurLaneModManager.Ui.Animations;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.DesktopApp.Pages;

/// <summary>
/// A mod's details, read only, opened from the library: the preview with the name on the left, what the catalog knows
/// and the game files on the right.
/// </summary>
public partial class ModDetailsPage : ContentPage
{
    // The band of the preview is at least this wide, and wider for a wide image while the fields keep their width.
    private const double MinimumBandWidth = 420;
    private const double MinimumFieldsWidth = 400;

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

    // The image is as tall as the page. The band is as wide as the image's shape makes it, between its minimum width and
    // what the fields leave; an upright image narrower than the band sits whole in the middle, and an image wider than
    // the band fills it and loses its sides. Without a known shape, the band has its minimum width and the frame fills it.
    private void ShowBandForSize()
    {
        double width = RootGrid.Width;
        double height = RootGrid.Height;
        if (width <= 0 || height <= 0)
            return;

        double? widthPerHeight = _viewModel.PreviewWidthPerHeight;
        double imageWidth = widthPerHeight is double shape ? height * shape : MinimumBandWidth;
        double widestBand = Math.Max(MinimumBandWidth, width - MinimumFieldsWidth);
        double bandWidth = Math.Clamp(imageWidth, MinimumBandWidth, widestBand);
        double frameWidth = Math.Min(imageWidth, bandWidth);
        bool isFrameNarrower = frameWidth < bandWidth;

        PreviewColumn.Width = new GridLength(bandWidth);
        PreviewFrame.WidthRequest = frameWidth;
        PreviewFrame.HorizontalOptions = isFrameNarrower ? LayoutOptions.Center : LayoutOptions.Fill;
        PreviewLeftFade.IsVisible = isFrameNarrower;
        PreviewRightFade.IsVisible = isFrameNarrower;
    }
}
