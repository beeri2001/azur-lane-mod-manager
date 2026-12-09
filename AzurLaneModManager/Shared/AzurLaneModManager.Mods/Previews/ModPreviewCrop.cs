namespace AzurLaneModManager.Mods.Previews;

/// <summary>
/// The part of an image that a frame filled with it shows: its left and top edge and its width and height, as fractions of the image's width and height (0 to 1).
/// The card image is created from the card's crop, and the preview editor shows the same one, so both always agree.
/// </summary>
public sealed class ModPreviewCrop
{
    public double Left { get; }

    public double Top { get; }

    public double Width { get; }

    public double Height { get; }

    /// <summary>
    /// The middle of the crop, across and down, as fractions of the image: where the crop is centred once it is kept inside the image.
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
        /// The part of an image <paramref name="imageWidthPerHeight"/> wide per its height that a frame <paramref name="frameWidthPerHeight"/> wide per its height shows
        ///  at <paramref name="zoom"/> (1: the image just covers the frame, losing what sticks out; below 1 the part is larger than the image, which leaves empty edges;
        ///  kept from <see cref="FindFittingZoom"/>, and at least <see cref="ModPreviewPlacement.MinimumZoom"/>, to <see cref="ModPreviewPlacement.MaximumZoom"/>),
        ///  as close to centred on <paramref name="centerX"/> and <paramref name="centerY"/> as fits inside the image; a part larger than the image is centred on it.
        /// </summary>
        public static ModPreviewCrop Covering(double imageWidthPerHeight, double frameWidthPerHeight, double centerX, double centerY, double zoom)
        {
            double lowestZoom = Math.Max(ModPreviewPlacement.MinimumZoom, FindFittingZoom(imageWidthPerHeight, frameWidthPerHeight));
            double clampedZoom = Math.Clamp(zoom, lowestZoom, ModPreviewPlacement.MaximumZoom);

            // An image wider than the frame covers it with its height, a narrower one with its width.
            bool isWiderThanFrame = imageWidthPerHeight >= frameWidthPerHeight;
            double height = (isWiderThanFrame ? 1 : imageWidthPerHeight / frameWidthPerHeight) / clampedZoom;
            double width = height * frameWidthPerHeight / imageWidthPerHeight;
            double left = KeepInside(centerX - (width / 2), width);
            double top = KeepInside(centerY - (height / 2), height);

            return new ModPreviewCrop(left, top, width, height);
        }

        /// <summary>
        /// The zoom at which the whole of an image <paramref name="imageWidthPerHeight"/> wide per its height fits a frame <paramref name="frameWidthPerHeight"/> wide
        ///  per its height, touching it on two sides: 1 when they have the same shape, lower the more their shapes differ.
        /// </summary>
        public static double FindFittingZoom(double imageWidthPerHeight, double frameWidthPerHeight) =>
            Math.Min(imageWidthPerHeight / frameWidthPerHeight, frameWidthPerHeight / imageWidthPerHeight);

        // A part smaller than the image stays inside it; a larger one, which has empty edges, is centred on it.
        private static double KeepInside(double start, double size) =>
            size < 1 ? Math.Clamp(start, 0, 1 - size) : (1 - size) / 2;
    }
}
