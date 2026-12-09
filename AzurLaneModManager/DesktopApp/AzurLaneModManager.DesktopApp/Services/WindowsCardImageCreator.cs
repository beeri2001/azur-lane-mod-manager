using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using AzurLaneModManager.Mods.Previews;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace AzurLaneModManager.DesktopApp.Services;

/// <summary>
/// Creates card images with Windows' own imaging.
/// The card's part of the preview is the placement's card crop (<see cref="ModPreviewPlacement.FindCardCrop"/>): the square the zoom leaves (the shorter
///  side divided by the zoom), as close to centred on the placement's centre point as fits in the image, as a card shows it.
/// Below a zoom of 1 the square is larger than the image on one side, and stays see-through where the image does not reach.
/// It is scaled down to at most <see cref="Size"/> pixels square (a smaller part keeps its size), and saved as a JPEG, or as a PNG when it has see-through pixels,
///  which a JPEG would turn black.
/// </summary>
public sealed class WindowsCardImageCreator : ICardImageCreator
{
    /// <summary>
    /// How wide and tall a card image is at most: sharp on the largest cards of both apps, and small to send and decode.
    /// </summary>
    public const uint Size = 512;

    private const string ImageQualityProperty = "ImageQuality";
    private const float JpegQuality = 0.9f;
    private const int BytesPerPixel = 4;
    private const byte Opaque = 255;

    public async Task<byte[]?> CreateAsync(byte[] image, ModPreviewPlacement placement)
    {
        using MemoryStream inputStream = new MemoryStream(image);
        using IRandomAccessStream input = inputStream.AsRandomAccessStream();
        try
        {
            BitmapDecoder decoder = await BitmapDecoder.CreateAsync(input);

            // The crop is the one the preview editor shows, on the image as it is shown (turned the way a photo says), in its own pixels.
            double imageWidth = decoder.OrientedPixelWidth;
            double imageHeight = decoder.OrientedPixelHeight;
            ModPreviewCrop crop = placement.FindCardCrop(imageWidth / imageHeight);
            double cropSide = crop.Width * imageWidth;
            double cropLeft = crop.Left * imageWidth;
            double cropTop = crop.Top * imageHeight;

            // The whole image is scaled first, so the crop's side becomes the card image's.
            uint outputSide = Math.Max(1, (uint)Math.Min(Size, Math.Floor(cropSide)));
            double scale = outputSide / cropSide;
            BitmapTransform transform = new BitmapTransform
            {
                ScaledWidth = Math.Max(1, (uint)Math.Round(decoder.PixelWidth * scale)),
                ScaledHeight = Math.Max(1, (uint)Math.Round(decoder.PixelHeight * scale)),
                InterpolationMode = BitmapInterpolationMode.Fant
            };
            using SoftwareBitmap scaledImage = await decoder.GetSoftwareBitmapAsync(
                BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied, transform, ExifOrientationMode.RespectExifOrientation, ColorManagementMode.DoNotColorManage);

            using SoftwareBitmap cardImage = Crop(scaledImage, (int)Math.Round(cropLeft * scale), (int)Math.Round(cropTop * scale), (int)outputSide);

            return await EncodeAsync(cardImage);
        }
        catch (COMException)
        {
            return null;
        }
    }

    // The square of side pixels whose top left corner lies at left and top in the scaled image's pixels.
    // A square that fits in the image is kept inside it (rounding can push it a pixel out); where a larger one (a zoom below 1) reaches past the image, its pixels
    //  stay see-through.
    private static SoftwareBitmap Crop(SoftwareBitmap scaledImage, int cropLeft, int cropTop, int side)
    {
        int imageWidth = scaledImage.PixelWidth;
        int imageHeight = scaledImage.PixelHeight;
        int left = side <= imageWidth ? Math.Clamp(cropLeft, 0, imageWidth - side) : cropLeft;
        int top = side <= imageHeight ? Math.Clamp(cropTop, 0, imageHeight - side) : cropTop;
        byte[] pixels = new byte[imageWidth * imageHeight * BytesPerPixel];
        scaledImage.CopyToBuffer(pixels.AsBuffer());

        int firstColumn = Math.Max(0, -left);
        int lastColumn = Math.Min(side, imageWidth - left);
        int firstRow = Math.Max(0, -top);
        int lastRow = Math.Min(side, imageHeight - top);
        byte[] cropped = new byte[side * side * BytesPerPixel];
        if (lastColumn > firstColumn)
        {
            int rowLength = (lastColumn - firstColumn) * BytesPerPixel;
            for (int row = firstRow; row < lastRow; row++)
            {
                int sourceIndex = (((top + row) * imageWidth) + left + firstColumn) * BytesPerPixel;
                int targetIndex = ((row * side) + firstColumn) * BytesPerPixel;
                Array.Copy(pixels, sourceIndex, cropped, targetIndex, rowLength);
            }
        }

        return SoftwareBitmap.CreateCopyFromBuffer(cropped.AsBuffer(), BitmapPixelFormat.Bgra8, side, side, BitmapAlphaMode.Premultiplied);
    }

    private static async Task<byte[]> EncodeAsync(SoftwareBitmap cardImage)
    {
        bool hasSeeThroughPixels = HasSeeThroughPixels(cardImage);

        using InMemoryRandomAccessStream output = new InMemoryRandomAccessStream();
        BitmapEncoder encoder;
        if (hasSeeThroughPixels)
        {
            encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, output);
        }
        else
        {
            BitmapPropertySet options = new BitmapPropertySet
            {
                [ImageQualityProperty] = new BitmapTypedValue(JpegQuality, Windows.Foundation.PropertyType.Single)
            };
            encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.JpegEncoderId, output, options);
        }

        encoder.SetSoftwareBitmap(cardImage);
        await encoder.FlushAsync();

        using Stream outputStream = output.AsStreamForRead();
        using MemoryStream file = new MemoryStream();
        outputStream.Seek(0, SeekOrigin.Begin);
        await outputStream.CopyToAsync(file);
        return file.ToArray();
    }

    private static bool HasSeeThroughPixels(SoftwareBitmap image)
    {
        byte[] pixels = new byte[image.PixelWidth * image.PixelHeight * BytesPerPixel];
        image.CopyToBuffer(pixels.AsBuffer());

        // Bgra8: every fourth byte, from the fourth, is a pixel's alpha.
        for (int index = BytesPerPixel - 1; index < pixels.Length; index += BytesPerPixel)
        {
            if (pixels[index] != Opaque)
                return true;
        }

        return false;
    }
}
