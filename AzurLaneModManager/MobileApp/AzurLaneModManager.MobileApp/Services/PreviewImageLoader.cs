using Android.Graphics;
using Android.Runtime;
using Bumptech.Glide;
using Bumptech.Glide.Request;
using Java.Util.Concurrent;

namespace AzurLaneModManager.MobileApp.Services;

/// <summary>
/// Loads a mod's preview image for the details page, scaled down to the size of the screen, in the background, so the page can fade the image in when it is loaded.
/// Loads through Glide, like MAUI's own images, so a preview that was shown before comes from Glide's caches.
/// Keeps the preview it loaded last: asking for it again gives the same load, so the page shows it at once when it opens for the same mod again.
/// </summary>
public sealed class PreviewImageLoader
{
    private string? _previewPath;
    private Task<Bitmap?>? _loading;

    /// <summary>
    /// The preview as an image to show, or null when the file cannot be read as an image (or is gone).
    /// </summary>
    public Task<Bitmap?> LoadAsync(string previewPath)
    {
        if (_loading is not null && !_loading.IsFaulted && _previewPath == previewPath)
            return _loading;

        _previewPath = previewPath;
        _loading = Task.Run(() => Load(previewPath));

        return _loading;
    }

    // Large enough to cover the screen in portrait, where the page fills the screen with the image; landscape shows it smaller, so the same image does after a rotation.
    // Kept in the app's own memory rather than the graphics memory, so the page can read the colours it shows under the status bar.
    private static Bitmap? Load(string previewPath)
    {
        Android.Util.DisplayMetrics screen = Android.App.Application.Context.Resources!.DisplayMetrics!;
        int width = Math.Min(screen.WidthPixels, screen.HeightPixels);
        int height = Math.Max(screen.WidthPixels, screen.HeightPixels);

        IFutureTarget target = Glide.With(Android.App.Application.Context)
            .AsBitmap()
            .Apply(new RequestOptions().DisallowHardwareConfig())
            .Load(previewPath)
            .Submit(width, height);

        try
        {
            return target.Get()!.JavaCast<Bitmap>();
        }
        catch (ExecutionException)
        {
            // Glide could not decode the file.
            return null;
        }
    }
}
