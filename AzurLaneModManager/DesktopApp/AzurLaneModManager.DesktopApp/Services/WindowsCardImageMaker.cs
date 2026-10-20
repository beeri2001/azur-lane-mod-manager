using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using AzurLaneModManager.Mods;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace AzurLaneModManager.DesktopApp.Services;

/// <summary>
/// Makes card images with Windows' own imaging. The card's part of the preview is the largest square the zoom leaves
/// (the shorter side divided by the zoom), as close to centred on the placement's centre point as fits in the image, as
/// a card shows it: a card fills its square with the image and crops what does not fit. It is scaled down to at most
/// <see cref="Size"/> pixels square (a smaller part keeps its size), and saved as a JPEG, or as a PNG when it has
/// see-through pixels, which a JPEG would turn black.
/// </summary>
public sealed class WindowsCardImageMaker : ICardImageMaker
{
    /// <summary>
    /// How wide and tall a card image is at most: sharp on the largest cards of both apps, and small to send and decode.
    /// </summary>
    public const uint Size = 512;

    private const string ImageQualityProperty = "ImageQuality";
    private const float JpegQuality = 0.9f;
    private const int BytesPerPixel = 4;
    private const byte Opaque = 255;

    public async Task<byte[]?> MakeAsync(byte[] image, ModPreviewPlacement placement)
    {
        using MemoryStream inputStream = new MemoryStream(image);
        using IRandomAccessStream input = inputStream.AsRandomAccessStream();
        try
        {
            BitmapDecoder decoder = await BitmapDecoder.CreateAsync(input);

            // The crop is worked out on the image as it is shown (turned the way a photo says), in its own pixels.
            double imageWidth = decoder.OrientedPixelWidth;
            double imageHeight = decoder.OrientedPixelHeight;
            double cropSide = Math.Min(imageWidth, imageHeight) / Math.Clamp(placement.CardZoom, ModPreviewPlacement.MinimumZoom, ModPreviewPlacement.MaximumZoom);
            double cropLeft = Math.Clamp((placement.CardCenterX * imageWidth) - (cropSide / 2), 0, imageWidth - cropSide);
            double cropTop = Math.Clamp((placement.CardCenterY * imageHeight) - (cropSide / 2), 0, imageHeight - cropSide);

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

            BitmapBounds bounds = FitBounds(scaledImage, cropLeft * scale, cropTop * scale, outputSide);
            using SoftwareBitmap cardImage = Crop(scaledImage, bounds);

            return await EncodeAsync(cardImage);
        }
        catch (COMException)
        {
            return null;
        }
    }

    // The crop in the scaled image's pixels, kept inside it (rounding can push it a pixel out).
    private static BitmapBounds FitBounds(SoftwareBitmap scaledImage, double left, double top, uint side)
    {
        uint width = Math.Min(side, (uint)scaledImage.PixelWidth);
        uint height = Math.Min(side, (uint)scaledImage.PixelHeight);
        uint x = (uint)Math.Clamp(Math.Round(left), 0, scaledImage.PixelWidth - width);
        uint y = (uint)Math.Clamp(Math.Round(top), 0, scaledImage.PixelHeight - height);

        return new BitmapBounds { X = x, Y = y, Width = width, Height = height };
    }

    private static SoftwareBitmap Crop(SoftwareBitmap scaledImage, BitmapBounds bounds)
    {
        byte[] pixels = new byte[scaledImage.PixelWidth * scaledImage.PixelHeight * BytesPerPixel];
        scaledImage.CopyToBuffer(pixels.AsBuffer());

        int rowLength = (int)bounds.Width * BytesPerPixel;
        byte[] cropped = new byte[rowLength * bounds.Height];
        for (int row = 0; row < bounds.Height; row++)
        {
            int sourceIndex = ((((int)bounds.Y + row) * scaledImage.PixelWidth) + (int)bounds.X) * BytesPerPixel;
            Array.Copy(pixels, sourceIndex, cropped, row * rowLength, rowLength);
        }

        return SoftwareBitmap.CreateCopyFromBuffer(cropped.AsBuffer(), BitmapPixelFormat.Bgra8, (int)bounds.Width, (int)bounds.Height, BitmapAlphaMode.Premultiplied);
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
