using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Previews;

namespace AzurLaneModManager.DesktopApp.Views;

/// <summary>
/// The preview editor's view of the whole image with the card's part marked (<see cref="Crop"/>).
/// The image is fitted in the view by its shape (<see cref="ImageWidthPerHeight"/>); until that is known it shows nothing.
/// </summary>
public partial class CropOverviewView : ContentView
{
    public static readonly BindableProperty SourceProperty = BindableProperty.Create(
        nameof(Source),
        typeof(ImageSource),
        typeof(CropOverviewView),
        propertyChanged: OnSourceChanged);

    public static readonly BindableProperty ImageWidthPerHeightProperty = BindableProperty.Create(
        nameof(ImageWidthPerHeight),
        typeof(double?),
        typeof(CropOverviewView),
        propertyChanged: OnLayoutChanged);

    public static readonly BindableProperty CropProperty = BindableProperty.Create(
        nameof(Crop),
        typeof(ModPreviewCrop),
        typeof(CropOverviewView),
        propertyChanged: OnLayoutChanged);

    public ImageSource? Source
    {
        get => (ImageSource?)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    public double? ImageWidthPerHeight
    {
        get => (double?)GetValue(ImageWidthPerHeightProperty);
        set => SetValue(ImageWidthPerHeightProperty, value);
    }

    public ModPreviewCrop? Crop
    {
        get => (ModPreviewCrop?)GetValue(CropProperty);
        set => SetValue(CropProperty, value);
    }

    public CropOverviewView()
    {
        InitializeComponent();

        SizeChanged += OnSizeChanged;
    }

    private static void OnSourceChanged(BindableObject bindable, object oldValue, object newValue)
    {
        CropOverviewView view = (CropOverviewView)bindable;
        view.WholeImage.Source = (ImageSource?)newValue;
        view.CroppedPart.Source = (ImageSource?)newValue;
    }

    private static void OnLayoutChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((CropOverviewView)bindable).PlaceImage();

    private void OnSizeChanged(object? sender, EventArgs eventArgs) =>
        PlaceImage();

    // The image as large as fits, centred; the card's part lies over it where the crop says.
    private void PlaceImage()
    {
        double? widthPerHeight = ImageWidthPerHeight;
        ModPreviewCrop? crop = Crop;
        bool canPlace = widthPerHeight is double shape && shape > 0 && crop is not null && Width > 0 && Height > 0;
        WholeImage.IsVisible = canPlace;
        CroppedPart.IsVisible = canPlace;
        CropLine.IsVisible = canPlace;
        if (!canPlace)
            return;

        double imageWidth = Math.Min(Width, Height * widthPerHeight!.Value);
        double imageHeight = imageWidth / widthPerHeight.Value;
        double imageLeft = (Width - imageWidth) / 2;
        double imageTop = (Height - imageHeight) / 2;
        Rect cropBounds = new Rect(imageLeft + (crop!.Left * imageWidth), imageTop + (crop.Top * imageHeight), crop.Width * imageWidth, crop.Height * imageHeight);

        AbsoluteLayout.SetLayoutBounds(WholeImage, new Rect(imageLeft, imageTop, imageWidth, imageHeight));
        AbsoluteLayout.SetLayoutBounds(CroppedPart, cropBounds);
        AbsoluteLayout.SetLayoutBounds(CropLine, cropBounds);
        CroppedPart.Crop = crop;
    }
}
