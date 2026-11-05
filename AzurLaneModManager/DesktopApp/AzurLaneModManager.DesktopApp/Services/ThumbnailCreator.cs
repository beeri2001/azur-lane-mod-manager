using System.Runtime.InteropServices;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace AzurLaneModManager.DesktopApp.Services;

/// <summary>
/// Creates a small copy of an image file, for showing many previews at once without decoding each at its full size (a
/// preview can be several thousand pixels wide).
/// </summary>
public sealed class ThumbnailCreator
{
    /// <summary>
    /// The image at <paramref name="imagePath"/>, scaled down to cover <paramref name="size"/> by <paramref name="size"/>
    /// pixels (its shorter side that long) and keeping its shape, as a PNG file; null when the file is not an image
    /// Windows can read. A smaller image keeps its size. Covering, not fitting: the pages fill a square with it, and a
    /// fitted image would be stretched to fill it, and blurred.
    /// </summary>
    /// <exception cref="IOException">The file could not be read.</exception>
    /// <exception cref="UnauthorizedAccessException">The file may not be read.</exception>
    public async Task<byte[]?> CreateAsync(string imagePath, uint size)
    {
        byte[] imageFile = await File.ReadAllBytesAsync(imagePath);
        using MemoryStream inputStream = new MemoryStream(imageFile);
        using IRandomAccessStream input = inputStream.AsRandomAccessStream();
        try
        {
            BitmapDecoder decoder = await BitmapDecoder.CreateAsync(input);
            // The image is scaled as it is stored, and turned the way the photo says only after that.
            double scale = Math.Min(1.0, (double)size / Math.Min(decoder.PixelWidth, decoder.PixelHeight));
            BitmapTransform transform = new BitmapTransform
            {
                ScaledWidth = Math.Max(1, (uint)(decoder.PixelWidth * scale)),
                ScaledHeight = Math.Max(1, (uint)(decoder.PixelHeight * scale)),
                InterpolationMode = BitmapInterpolationMode.Fant
            };
            using SoftwareBitmap bitmap = await decoder.GetSoftwareBitmapAsync(
                BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied, transform, ExifOrientationMode.RespectExifOrientation, ColorManagementMode.DoNotColorManage);

            using InMemoryRandomAccessStream output = new InMemoryRandomAccessStream();
            BitmapEncoder encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, output);
            encoder.SetSoftwareBitmap(bitmap);
            await encoder.FlushAsync();

            using Stream outputStream = output.AsStreamForRead();
            using MemoryStream thumbnail = new MemoryStream();
            outputStream.Seek(0, SeekOrigin.Begin);
            await outputStream.CopyToAsync(thumbnail);
            return thumbnail.ToArray();
        }
        catch (COMException)
        {
            return null;
        }
    }
}
