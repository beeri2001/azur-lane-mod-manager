using System.ComponentModel;
using Android.Graphics;
using AzurLaneModManager.MobileApp.Services;
using AzurLaneModManager.MobileApp.ViewModels;
using AzurLaneModManager.Mods.Previews;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Animations;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.MobileApp.Pages;

/// <summary>
/// The details of a mod, over its preview image as the page's background: the head (name, state, install button) and the cards under each other in portrait, and
///  next to each other in landscape.
/// </summary>
public partial class ModDetailsPage : ContentPage
{
    // How much of the page's height at least stays free for the image in portrait, before the head starts.
    private const double PortraitImageShare = 0.35;
    // The band of the page the image may use in landscape, as shares of the page's width: it starts a little in from the left edge and ends where the cards begin.
    private const double LandscapeBandStartShare = 0.10;
    private const double LandscapeBandWidthShare = 0.56;
    // How bright what lies under the status bar is at least, from 0 (black) to 1 (white), for the clock and the icons there to turn dark.
    private const double LightUnderStatusBar = 0.6;

    private readonly ModDetailsViewModel _viewModel;
    private readonly PreviewImageLoader _previewImageLoader;
    private readonly IErrorReporter _errorReporter;
    private readonly Tween _previewFadeIn;
    private readonly Tween _previewHide;
    private ModListItem? _watchedItem;
    private string? _shownPreviewPath;
    private Bitmap? _preview;
    private bool _isShown;

    public ModDetailsPage(ModDetailsViewModel viewModel, PreviewImageLoader previewImageLoader, IErrorReporter errorReporter)
    {
        _viewModel = viewModel;
        _previewImageLoader = previewImageLoader;
        _errorReporter = errorReporter;

        InitializeComponent();
        BindingContext = _viewModel;

        _previewFadeIn = new Tween(PreviewImage)
            .OpacityTo(1)
            .Over(AppAnimations.ImageFade)
            .Ease(AppAnimations.Easing)
            .AfterFinish(_ => ShowStatusBarIconsForPage());
        _previewHide = new Tween(PreviewImage)
            .OpacityTo(0);

        Loaded += OnLoaded;
        PreviewImage.HandlerChanged += OnPreviewImageHandlerChanged;
    }

    // The page is shown again for another mod, with another preview, which may have another shape.
    protected override void OnAppearing()
    {
        base.OnAppearing();

        _isShown = true;
        WatchItem(_viewModel.Item);
        ShowPreview();
        ShowLayoutForSize();
    }

    // The page slides away over the dark navigation bar, so the status bar's icons turn light as it starts closing, not only once its window is gone.
    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        _isShown = false;
        WatchItem(null);
        ShowStatusBarIcons(dark: false);
    }

    private void OnRootGridSizeChanged(object? sender, EventArgs eventArgs) =>
        ShowLayoutForSize();

    // A sync can replace the mod's preview while the page is open.
    private void WatchItem(ModListItem? item)
    {
        if (_watchedItem is not null)
            _watchedItem.PropertyChanged -= OnItemPropertyChanged;

        _watchedItem = item;
        if (_watchedItem is not null)
            _watchedItem.PropertyChanged += OnItemPropertyChanged;
    }

    private void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName != nameof(ModListItem.PreviewPath))
            return;

        ShowPreview();
        ShowLayoutForSize();
    }

    // A preview that is loaded already shows at once; one that is still loading fades in when it is.
    // A changed zoom comes with a new revision of the mod, whose preview is downloaded again, so it is set with the preview.
    private void ShowPreview()
    {
        PreviewZoom.Zoom = _viewModel.Item?.Mod.PreviewPlacement.DetailsZoom ?? ModPreviewPlacement.DefaultZoom;

        string? previewPath = _viewModel.Item?.PreviewPath;
        if (previewPath == _shownPreviewPath)
            return;

        _shownPreviewPath = previewPath;
        if (previewPath is null)
        {
            SetPreview(null);
            return;
        }

        Task<Bitmap?> loading = _previewImageLoader.LoadAsync(previewPath);
        if (loading.IsCompletedSuccessfully)
        {
            SetPreview(loading.Result);
            _previewFadeIn.Complete();
            return;
        }

        SetPreview(null);
        _previewHide.Complete();
        Task.Run(FadeInWhenLoadedAsync);

        async Task FadeInWhenLoadedAsync()
        {
            try
            {
                Bitmap? preview = await loading;
                MainThread.BeginInvokeOnMainThread(() => FadeInPreview(previewPath, preview));
            }
            catch (Exception exception)
            {
                _errorReporter.Report(exception, "Loading the mod's preview");
            }
        }
    }

    // A preview that took longer than the page; skipped when the page shows another mod's preview by now.
    private void FadeInPreview(string previewPath, Bitmap? preview)
    {
        if (previewPath != _shownPreviewPath)
            return;

        SetPreview(preview);
        _previewFadeIn.Run();
    }

    private void SetPreview(Bitmap? preview)
    {
        _preview = preview;
        PreviewZoom.ImageWidthPerHeight = preview is not null && preview.Height > 0 ? (double)preview.Width / preview.Height : null;
        ShowPreviewInImage();
        ShowStatusBarIconsForPage();
    }

    // The image may get its Android view after the preview arrived.
    private void OnPreviewImageHandlerChanged(object? sender, EventArgs eventArgs) =>
        ShowPreviewInImage();

    private void ShowPreviewInImage()
    {
        if (PreviewImage.Handler?.PlatformView is Android.Widget.ImageView imageView)
            imageView.SetImageBitmap(_preview);
    }

    // The page opens over the library's dark navigation bar, so its icons start light, like the library's, until the page has read what it shows.
    private void OnLoaded(object? sender, EventArgs eventArgs)
    {
        ShowStatusBarIcons(dark: false);
        ShowStatusBarIconsForPage();
    }

    // The page lies under the status bar, with the preview at its top, whose colours are only known once it shows: the clock and the icons there turn dark over a
    //  light top and light over a dark one.
    // The page reads what it shows there once it has laid itself out again.
    private void ShowStatusBarIconsForPage()
    {
        if (Handler?.PlatformView is not Android.Views.View pageView)
            return;

        pageView.Post(ShowStatusBarIconsForWhatIsShown);

        void ShowStatusBarIconsForWhatIsShown()
        {
            if (!_isShown)
                return;

            // A preview that is still loading or fading in is read once it shows fully, so the icons do not follow what lies under it until then.
            if (_shownPreviewPath is not null && PreviewImage.Opacity < 1)
                return;

            double? brightness = ReadBrightnessUnderStatusBar(pageView);
            if (brightness is double shownBrightness)
                ShowStatusBarIcons(dark: shownBrightness >= LightUnderStatusBar);
        }
    }

    // Draws the top of the page, as high as the status bar, into an image of its own, and averages how bright its pixels are; null when the page has no size yet.
    private double? ReadBrightnessUnderStatusBar(Android.Views.View pageView)
    {
        if (RootGrid.Handler?.PlatformView is not Android.Views.View rootView)
            return null;

        int width = rootView.Width;
        int height = pageView.RootWindowInsets?.GetInsets(Android.Views.WindowInsets.Type.StatusBars()).Top ?? 0;
        if (width <= 0 || height <= 0)
            return null;

        using Bitmap strip = Bitmap.CreateBitmap(width, height, Bitmap.Config.Argb8888!);
        using (Canvas canvas = new Canvas(strip))
            rootView.Draw(canvas);

        int[] pixels = new int[width * height];
        strip.GetPixels(pixels, 0, width, 0, 0, width, height);

        double total = 0;
        foreach (int pixel in pixels)
        {
            Android.Graphics.Color color = new Android.Graphics.Color(pixel);
            total += (0.299 * color.R + 0.587 * color.G + 0.114 * color.B) / 255;
        }

        return total / pixels.Length;
    }

    // As a modal page it has a window of its own: the setting is made on that window, and is gone with it when the page closes.
    private void ShowStatusBarIcons(bool dark)
    {
        if (Handler?.PlatformView is not Android.Views.View pageView)
            return;

        int lightStatusBars = (int)Android.Views.WindowInsetsControllerAppearance.LightStatusBars;
        int appearance = dark ? lightStatusBars : 0;
        pageView.WindowInsetsController?.SetSystemBarsAppearance(appearance, lightStatusBars);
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

        ShowStatusBarIconsForPage();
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

    // The image is always as tall as the page.
    // An upright image is shown whole, in a frame as wide as its shape makes it at that height, in the middle of the band.
    // An image too wide for the band fills the band and loses its sides.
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

    // The shape of an image file as its width per height, read from the file's header without loading the image; null when there is no file or it is not an image.
    private static double? ReadWidthPerHeight(string? imagePath)
    {
        if (imagePath is null)
            return null;

        using BitmapFactory.Options options = new BitmapFactory.Options { InJustDecodeBounds = true };
        BitmapFactory.DecodeFile(imagePath, options);

        return options.OutWidth > 0 && options.OutHeight > 0 ? (double)options.OutWidth / options.OutHeight : null;
    }
}
