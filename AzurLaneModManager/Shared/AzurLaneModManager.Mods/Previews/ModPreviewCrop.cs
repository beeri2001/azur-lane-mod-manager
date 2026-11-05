namespace AzurLaneModManager.Mods.Previews;

/// <summary>
/// The part of an image that a frame filled with it shows: its left and top edge and its width and height, as
/// fractions of the image's width and height (0 to 1). The card image is created from the card's crop, and the preview
/// editor shows the same one, so both always agree.
/// </summary>
public sealed class ModPreviewCrop
{
    public double Left { get; }

    public double Top { get; }

    public double Width { get; }

    public double Height { get; }

    /// <summary>
    /// The middle of the crop, across and down, as fractions of the image: where the crop is centred once it is kept
    /// inside the image.
    /// </summary>
    public double CenterX => Left + (Width / 2);

    public double CenterY => Top + (Height / 2);

    private ModPreviewCrop(double left, double top, double width, double height)
    {
        Left = left;
        Top = top;
        Width = width;
        Height = height;
    }

    /// <summary>
    /// Works out crops.
    /// </summary>
    public static class Factory
    {
        /// <summary>
        /// The part of an image <paramref name="imageWidthPerHeight"/> wide per its height that a frame
        /// <paramref name="frameWidthPerHeight"/> wide per its height shows when the image covers it at
        /// <paramref name="zoom"/> (1: the image just covers the frame, losing what sticks out; kept within
        /// <see cref="ModPreviewPlacement.MinimumZoom"/> and <see cref="ModPreviewPlacement.MaximumZoom"/>), as close
        /// to centred on <paramref name="centerX"/> and <paramref name="centerY"/> as fits inside the image.
        /// </summary>
        public static ModPreviewCrop Covering(double imageWidthPerHeight, double frameWidthPerHeight, double centerX, double centerY, double zoom)
        {
            double clampedZoom = Math.Clamp(zoom, ModPreviewPlacement.MinimumZoom, ModPreviewPlacement.MaximumZoom);

            // An image wider than the frame covers it with its height, a narrower one with its width.
            bool isWiderThanFrame = imageWidthPerHeight >= frameWidthPerHeight;
            double height = (isWiderThanFrame ? 1 : imageWidthPerHeight / frameWidthPerHeight) / clampedZoom;
            double width = height * frameWidthPerHeight / imageWidthPerHeight;
            double left = Math.Clamp(centerX - (width / 2), 0, 1 - width);
            double top = Math.Clamp(centerY - (height / 2), 0, 1 - height);

            return new ModPreviewCrop(left, top, width, height);
        }
    }
}
