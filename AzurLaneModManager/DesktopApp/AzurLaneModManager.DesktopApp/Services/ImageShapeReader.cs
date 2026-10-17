using System.Runtime.InteropServices;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace AzurLaneModManager.DesktopApp.Services;

/// <summary>
/// Reads the shape of an image file from its header, without decoding the picture.
/// </summary>
public sealed class ImageShapeReader
{
    /// <summary>
    /// The image's width per height, or null when <paramref name="imageFile"/> is not an image Windows can read.
    /// </summary>
    public async Task<double?> ReadWidthPerHeightAsync(byte[] imageFile)
    {
        using MemoryStream stream = new MemoryStream(imageFile);
        using IRandomAccessStream randomAccessStream = stream.AsRandomAccessStream();
        BitmapDecoder decoder;
        try
        {
            decoder = await BitmapDecoder.CreateAsync(randomAccessStream);
        }
        catch (COMException)
        {
            return null;
        }

        return decoder.OrientedPixelWidth > 0 && decoder.OrientedPixelHeight > 0 ? (double)decoder.OrientedPixelWidth / decoder.OrientedPixelHeight : null;
    }
}
