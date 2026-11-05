using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Previews;

namespace AzurLaneModManager.DesktopApp.Views;

/// <summary>
/// Shows the part of an image that <see cref="Crop"/> says, filling the view: the preview editor's card frame and its
/// small card. Without a crop or a size it shows nothing.
/// </summary>
public partial class CroppedImageView : ContentView
{
    public static readonly BindableProperty SourceProperty = BindableProperty.Create(
        nameof(Source),
        typeof(ImageSource),
        typeof(CroppedImageView),
        propertyChanged: OnSourceChanged);

    public static readonly BindableProperty CropProperty = BindableProperty.Create(
        nameof(Crop),
        typeof(ModPreviewCrop),
        typeof(CroppedImageView),
        propertyChanged: OnCropChanged);

    public ImageSource? Source
    {
        get => (ImageSource?)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    public ModPreviewCrop? Crop
    {
        get => (ModPreviewCrop?)GetValue(CropProperty);
        set => SetValue(CropProperty, value);
    }

    public CroppedImageView()
    {
        InitializeComponent();

        SizeChanged += OnSizeChanged;
    }

    private static void OnSourceChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((CroppedImageView)bindable).CroppedImage.Source = (ImageSource?)newValue;

    private static void OnCropChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((CroppedImageView)bindable).PlaceImage();

    private void OnSizeChanged(object? sender, EventArgs eventArgs) =>
        PlaceImage();

    // The crop's width of the image is the view's width, so the whole image is the view's width divided by it; the
    // crop's left edge lies on the view's.
    private void PlaceImage()
    {
        ModPreviewCrop? crop = Crop;
        if (crop is null || Width <= 0 || Height <= 0 || crop.Width <= 0 || crop.Height <= 0)
        {
            CroppedImage.IsVisible = false;
            return;
        }

        double imageWidth = Width / crop.Width;
        double imageHeight = Height / crop.Height;
        AbsoluteLayout.SetLayoutBounds(CroppedImage, new Rect(-crop.Left * imageWidth, -crop.Top * imageHeight, imageWidth, imageHeight));
        CroppedImage.IsVisible = true;
    }
}
