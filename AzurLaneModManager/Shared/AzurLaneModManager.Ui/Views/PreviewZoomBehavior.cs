using AzurLaneModManager.Mods.Previews;

namespace AzurLaneModManager.Ui.Views;

/// <summary>
/// Shows a preview image at a details page's zoom (<see cref="ModPreviewPlacement.DetailsZoom"/>) around its middle, in the frame the image fills.
/// From 1 the image covers the frame, enlarged by the zoom; below 1 it is shown whole, as large as the zoom makes it, down to where it just fits the frame.
/// The image's own size is the frame's: it shrinks or enlarges only as it is drawn, and the frame cuts off what that pushes out.
/// </summary>
public sealed class PreviewZoomBehavior : Behavior<Image>
{
    public static readonly BindableProperty ZoomProperty = BindableProperty.Create(
        nameof(Zoom),
        typeof(double),
        typeof(PreviewZoomBehavior),
        ModPreviewPlacement.DefaultZoom,
        propertyChanged: OnLayoutChanged);

    public static readonly BindableProperty ImageWidthPerHeightProperty = BindableProperty.Create(
        nameof(ImageWidthPerHeight),
        typeof(double?),
        typeof(PreviewZoomBehavior),
        propertyChanged: OnLayoutChanged);

    public double Zoom
    {
        get => (double)GetValue(ZoomProperty);
        set => SetValue(ZoomProperty, value);
    }

    /// <summary>
    /// The shape of the picture, its width per height; without it, the image is enlarged by the zoom from 1 only.
    /// </summary>
    public double? ImageWidthPerHeight
    {
        get => (double?)GetValue(ImageWidthPerHeightProperty);
        set => SetValue(ImageWidthPerHeightProperty, value);
    }

    private Image? _image;

    // A behavior does not take its image's binding context by itself.
    protected override void OnAttachedTo(Image bindable)
    {
        base.OnAttachedTo(bindable);
        _image = bindable;
        BindingContext = bindable.BindingContext;
        bindable.BindingContextChanged += OnImageBindingContextChanged;
        bindable.SizeChanged += OnImageSizeChanged;
        PlaceImage();
    }

    protected override void OnDetachingFrom(Image bindable)
    {
        bindable.BindingContextChanged -= OnImageBindingContextChanged;
        bindable.SizeChanged -= OnImageSizeChanged;
        _image = null;
        base.OnDetachingFrom(bindable);
    }

    private static void OnLayoutChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((PreviewZoomBehavior)bindable).PlaceImage();

    private void OnImageBindingContextChanged(object? sender, EventArgs eventArgs) =>
        BindingContext = _image?.BindingContext;

    private void OnImageSizeChanged(object? sender, EventArgs eventArgs) =>
        PlaceImage();

    // Below 1 the whole picture shows: fitted to the frame it is drawn at the fitting zoom, so it is scaled by the share of that the zoom is.
    private void PlaceImage()
    {
        Image? image = _image;
        if (image is null)
            return;

        double zoom = Zoom;
        if (zoom >= 1 || ImageWidthPerHeight is not double imageWidthPerHeight || imageWidthPerHeight <= 0 || image.Width <= 0 || image.Height <= 0)
        {
            image.Aspect = Aspect.AspectFill;
            image.Scale = Math.Max(1, zoom);
            return;
        }

        double fittingZoom = ModPreviewCrop.Factory.FindFittingZoom(imageWidthPerHeight, image.Width / image.Height);
        if (fittingZoom >= 1)
        {
            image.Aspect = Aspect.AspectFill;
            image.Scale = 1;
            return;
        }

        image.Aspect = Aspect.AspectFit;
        image.Scale = Math.Max(zoom, fittingZoom) / fittingZoom;
    }
}
