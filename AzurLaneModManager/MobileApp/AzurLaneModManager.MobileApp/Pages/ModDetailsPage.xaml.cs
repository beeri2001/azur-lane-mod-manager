using Android.Graphics;
using AzurLaneModManager.MobileApp.ViewModels;

namespace AzurLaneModManager.MobileApp.Pages;

/// <summary>
/// The details of a mod, over its preview image as the page's background: the head (name, state, install button) and
/// the cards under each other in portrait, and next to each other in landscape.
/// </summary>
public partial class ModDetailsPage : ContentPage
{
    // How much of the page's height at least stays free for the image in portrait, before the head starts.
    private const double PortraitImageShare = 0.35;
    // The band of the page the image may use in landscape, as shares of the page's width: it starts a little in from
    // the left edge and ends where the cards begin.
    private const double LandscapeBandStartShare = 0.10;
    private const double LandscapeBandWidthShare = 0.56;

    private readonly ModDetailsViewModel _viewModel;

    public ModDetailsPage(ModDetailsViewModel viewModel)
    {
        _viewModel = viewModel;

        InitializeComponent();
        BindingContext = _viewModel;

        Loaded += OnLoaded;
    }

    // The page is shown again for another mod, whose preview may have another shape.
    protected override void OnAppearing()
    {
        base.OnAppearing();

        ShowLayoutForSize();
    }

    private void OnRootGridSizeChanged(object? sender, EventArgs eventArgs) =>
        ShowLayoutForSize();

    // The page is dark in both themes and lies under the status bar, so the clock and the icons there are light. As a
    // modal page it has a window of its own: the setting is made on that window, and is gone with it when the page
    // closes. Android versions before 11 keep their own colours.
    private void OnLoaded(object? sender, EventArgs eventArgs)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(30))
            return;

        if (Handler?.PlatformView is not Android.Views.View pageView)
            return;

        pageView.WindowInsetsController?.SetSystemBarsAppearance(0, (int)Android.Views.WindowInsetsControllerAppearance.LightStatusBars);
    }

    private void ShowLayoutForSize()
    {
        double width = RootGrid.Width;
        double height = RootGrid.Height;
        if (width <= 0 || height <= 0)
            return;

        bool isLandscape = width > height;
        PortraitLayout.IsVisible = !isLandscape;
        LandscapeLayout.IsVisible = isLandscape;
        PortraitContent.MinimumHeightRequest = height;
        PortraitImageSpace.MinimumHeightRequest = height * PortraitImageShare;

        if (isLandscape)
            ShowPreviewInBand(width, height);
        else
            ShowPreviewCoveringThePage();
    }

    private void ShowPreviewCoveringThePage()
    {
        PreviewBand.HorizontalOptions = LayoutOptions.Fill;
        PreviewBand.WidthRequest = -1;
        PreviewBand.Margin = Thickness.Zero;
        PreviewFrame.HorizontalOptions = LayoutOptions.Fill;
        PreviewFrame.WidthRequest = -1;
        PreviewLeftFade.IsVisible = false;
        PreviewRightFade.IsVisible = false;
    }

    // The image is always as tall as the page. An upright image is shown whole, in a frame as wide as its shape makes
    // it at that height, in the middle of the band. An image too wide for the band fills the band and loses its sides.
    // A mod without a preview fills the band with its placeholder colour.
    private void ShowPreviewInBand(double pageWidth, double pageHeight)
    {
        double bandWidth = pageWidth * LandscapeBandWidthShare;
        double? widthPerHeight = ReadWidthPerHeight(_viewModel.Item?.PreviewPath);
        double frameWidth = widthPerHeight is double shape ? Math.Min(pageHeight * shape, bandWidth) : bandWidth;

        PreviewBand.HorizontalOptions = LayoutOptions.Start;
        PreviewBand.WidthRequest = bandWidth;
        PreviewBand.Margin = new Thickness(pageWidth * LandscapeBandStartShare, 0, 0, 0);
        PreviewFrame.HorizontalOptions = LayoutOptions.Center;
        PreviewFrame.WidthRequest = frameWidth;
        PreviewLeftFade.IsVisible = true;
        PreviewRightFade.IsVisible = true;
    }

    // The shape of an image file as its width per height, read from the file's header without loading the image; null
    // when there is no file or it is not an image.
    private static double? ReadWidthPerHeight(string? imagePath)
    {
        if (imagePath is null)
            return null;

        using BitmapFactory.Options options = new BitmapFactory.Options { InJustDecodeBounds = true };
        BitmapFactory.DecodeFile(imagePath, options);

        return options.OutWidth > 0 && options.OutHeight > 0 ? (double)options.OutWidth / options.OutHeight : null;
    }
}
