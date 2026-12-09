namespace AzurLaneModManager.Mods.Previews;

/// <summary>
/// How a mod's preview image is placed where the apps show it, set in the desktop app's preview editor.
/// The card's frame is a square in both apps, so its part of the image is one fixed crop: a centre point and a zoom.
/// The details page shows the image in a different shape per device and orientation, so it only has a zoom around the image's middle.
/// A zoom of 1 is the image just covering its frame; below 1 it shrinks until the whole image fits (<see cref="ModPreviewCrop.Factory.FindFittingZoom"/>),
///  with empty edges where it does not reach.
/// </summary>
public class ModPreviewPlacement
{
    /// <summary>
    /// The lowest zoom stored: the whole of an image five times as wide as tall fits a square at it.
    /// Each frame limits the zoom further, to the zoom at which the whole image fits it.
    /// </summary>
    public const double MinimumZoom = 0.2;

    public const double DefaultZoom = 1;

    public const double MaximumZoom = 5;

    /// <summary>
    /// The middle of the card's part of the image, across, as a fraction of the image's width (0 to 1).
    /// As close to it as the image can be placed while it fills the card.
    /// </summary>
    public double CardCenterX { get; set; } = 0.5;

    /// <summary>
    /// The middle of the card's part of the image, down, as a fraction of the image's height (0 to 1).
    /// </summary>
    public double CardCenterY { get; set; } = 0.5;

    public double CardZoom { get; set; } = DefaultZoom;

    public double DetailsZoom { get; set; } = DefaultZoom;

    /// <summary>
    /// Whether every value is within its limits: the centre inside the image, each zoom from <see cref="MinimumZoom"/> to <see cref="MaximumZoom"/>.
    /// </summary>
    public bool IsWithinLimits() =>
        IsFraction(CardCenterX) && IsFraction(CardCenterY) && IsZoom(CardZoom) && IsZoom(DetailsZoom);

    /// <summary>
    /// The part of an image <paramref name="imageWidthPerHeight"/> wide per its height that the card's square frame shows.
    /// </summary>
    public ModPreviewCrop FindCardCrop(double imageWidthPerHeight) =>
        ModPreviewCrop.Factory.Covering(imageWidthPerHeight, 1, CardCenterX, CardCenterY, CardZoom);

    public ModPreviewPlacement Copy() =>
        new ModPreviewPlacement
        {
            CardCenterX = CardCenterX,
            CardCenterY = CardCenterY,
            CardZoom = CardZoom,
            DetailsZoom = DetailsZoom
        };

    private static bool IsFraction(double value) =>
        value is >= 0 and <= 1;

    private static bool IsZoom(double value) =>
        value is >= MinimumZoom and <= MaximumZoom;
}
