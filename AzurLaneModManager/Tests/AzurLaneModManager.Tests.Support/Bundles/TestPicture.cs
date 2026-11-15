namespace AzurLaneModManager.Tests.Support.Bundles;

/// <summary>
/// A picture for the tests: its size and its RGBA pixels, top row first.
/// </summary>
public sealed class TestPicture
{
    public int Width { get; }

    public int Height { get; }

    public byte[] Pixels { get; }

    public TestPicture(int width, int height, byte[] pixels)
    {
        Width = width;
        Height = height;
        Pixels = pixels;
    }

    /// <summary>
    /// The colour of the pixel at <paramref name="x"/>, <paramref name="y"/> (from the top-left corner).
    /// </summary>
    public (byte Red, byte Green, byte Blue, byte Alpha) At(int x, int y)
    {
        int at = (y * Width + x) * 4;
        return (Pixels[at], Pixels[at + 1], Pixels[at + 2], Pixels[at + 3]);
    }

    public static class Factory
    {
        /// <summary>
        /// A picture of one colour.
        /// </summary>
        public static TestPicture Solid(int width, int height, byte red, byte green, byte blue, byte alpha = 255) =>
            TopAndBottom(width, height, (red, green, blue, alpha), (red, green, blue, alpha));

        /// <summary>
        /// A picture whose top half has one colour and its bottom half another, to tell up from down.
        /// </summary>
        public static TestPicture TopAndBottom(int width, int height, (byte Red, byte Green, byte Blue, byte Alpha) top, (byte Red, byte Green, byte Blue, byte Alpha) bottom)
        {
            byte[] pixels = new byte[width * height * 4];
            for (int row = 0; row < height; row++)
            {
                (byte red, byte green, byte blue, byte alpha) = row < height / 2 ? top : bottom;
                for (int column = 0; column < width; column++)
                {
                    int at = (row * width + column) * 4;
                    pixels[at] = red;
                    pixels[at + 1] = green;
                    pixels[at + 2] = blue;
                    pixels[at + 3] = alpha;
                }
            }

            return new TestPicture(width, height, pixels);
        }
    }
}
