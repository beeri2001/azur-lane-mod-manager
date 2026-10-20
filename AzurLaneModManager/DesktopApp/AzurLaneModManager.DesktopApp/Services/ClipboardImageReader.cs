using System.Runtime.InteropServices;
using AzurLaneModManager.DesktopApp.Storage;
using Windows.ApplicationModel.DataTransfer;
using Windows.Graphics.Imaging;
using Windows.Storage;
using Windows.Storage.Streams;
// MAUI and Windows both have these names: the clipboard and its data are Windows' (MAUI's clipboard holds only text).
using Clipboard = Windows.ApplicationModel.DataTransfer.Clipboard;
using DataPackageView = Windows.ApplicationModel.DataTransfer.DataPackageView;

namespace AzurLaneModManager.DesktopApp.Services;

/// <summary>
/// Reads an image from Windows' clipboard: a picture that was copied (a screenshot, an image from a browser or an image
/// editor), or an image file copied in the Explorer, which counts as that file.
/// </summary>
public sealed class ClipboardImageReader
{
    // The images the preview's picker offers.
    private static readonly HashSet<string> ImageExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg", ".webp" };

    // Another program (a clipboard manager, Windows' clipboard history) often holds the clipboard open for a moment
    // right after a copy.
    private static readonly TimeSpan BusyRetryDelay = TimeSpan.FromMilliseconds(100);
    private const int BusyAttempts = 5;

    private readonly PastedImageStorage _pastedImageStorage;

    /// <summary>
    /// What the clipboard holds changed, copied in this app or another.
    /// </summary>
    public event EventHandler<object> ContentChanged
    {
        add => Clipboard.ContentChanged += value;
        remove => Clipboard.ContentChanged -= value;
    }

    public ClipboardImageReader(PastedImageStorage pastedImageStorage)
    {
        _pastedImageStorage = pastedImageStorage;
    }

    /// <summary>
    /// Whether the clipboard holds a picture or an image file. False while another program holds the clipboard open.
    /// </summary>
    /// <exception cref="InvalidOperationException">Not called on the main thread, which the clipboard belongs to.</exception>
    public async Task<bool> ContainsImageAsync()
    {
        CheckMainThread();
        DataPackageView? content = await ReadContentAsync();
        if (content is null)
            return false;

        return content.Contains(StandardDataFormats.Bitmap) || await FindImageFilePathAsync(content) is not null;
    }

    /// <summary>
    /// The clipboard's image as a file: a copied image file is that file itself, a picture is written as a PNG to the
    /// <see cref="PastedImageStorage"/>. Null when the clipboard holds neither, or its picture cannot be read.
    /// </summary>
    /// <exception cref="InvalidOperationException">Not called on the main thread, which the clipboard belongs to.</exception>
    /// <exception cref="IOException">The picture's file could not be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The picture's file may not be written.</exception>
    public async Task<string?> SaveImageAsync()
    {
        CheckMainThread();
        DataPackageView? content = await ReadContentAsync();
        if (content is null)
            return null;

        // A copied file first: an image from a browser can come as both, and the file is the original.
        string? imageFilePath = await FindImageFilePathAsync(content);
        if (imageFilePath is not null)
            return imageFilePath;

        if (!content.Contains(StandardDataFormats.Bitmap))
            return null;

        byte[]? pngFile = await EncodePngAsync(content);
        return pngFile is null ? null : await _pastedImageStorage.WriteAsync(pngFile);
    }

    private static void CheckMainThread()
    {
        if (!MainThread.IsMainThread)
            throw new InvalidOperationException("The clipboard can only be read on the main thread.");
    }

    // Tried a few times, a moment apart, while another program holds the clipboard open; null when it stays open.
    private static async Task<DataPackageView?> ReadContentAsync()
    {
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                return Clipboard.GetContent();
            }
            catch (COMException) when (attempt < BusyAttempts)
            {
                await Task.Delay(BusyRetryDelay);
            }
            catch (COMException)
            {
                return null;
            }
        }
    }

    // The first copied file that is an image by its extension; its content is checked when it is used, as a chosen
    // file's is.
    private static async Task<string?> FindImageFilePathAsync(DataPackageView content)
    {
        if (!content.Contains(StandardDataFormats.StorageItems))
            return null;

        IReadOnlyList<IStorageItem> items;
        try
        {
            items = await content.GetStorageItemsAsync();
        }
        catch (COMException)
        {
            return null;
        }

        IEnumerable<string> query =
            from item in items
            where item is StorageFile
            where !string.IsNullOrEmpty(item.Path)
            where ImageExtensions.Contains(Path.GetExtension(item.Path))
            select item.Path;

        string? imageFilePath = query.FirstOrDefault();

        return imageFilePath;
    }

    private static async Task<byte[]?> EncodePngAsync(DataPackageView content)
    {
        try
        {
            RandomAccessStreamReference reference = await content.GetBitmapAsync();
            using IRandomAccessStreamWithContentType input = await reference.OpenReadAsync();
            BitmapDecoder decoder = await BitmapDecoder.CreateAsync(input);
            using SoftwareBitmap picture = await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied);

            using InMemoryRandomAccessStream output = new InMemoryRandomAccessStream();
            BitmapEncoder encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, output);
            encoder.SetSoftwareBitmap(picture);
            await encoder.FlushAsync();

            using Stream outputStream = output.AsStreamForRead();
            using MemoryStream file = new MemoryStream();
            outputStream.Seek(0, SeekOrigin.Begin);
            await outputStream.CopyToAsync(file);
            return file.ToArray();
        }
        catch (COMException)
        {
            return null;
        }
    }
}
