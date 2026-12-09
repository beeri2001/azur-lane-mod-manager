using Microsoft.UI;
using Microsoft.Windows.Storage.Pickers;

namespace AzurLaneModManager.DesktopApp.Services;

/// <summary>
/// Asks the user for a directory or a file with Windows' own pickers, over the app's window.
/// </summary>
/// <remarks>
/// These are the Windows App SDK's pickers, which return paths.
/// The older WinRT pickers in Windows.Storage.Pickers fail with an unspecified error on anything chosen under the Temp directory.
/// </remarks>
public sealed class PathPicker
{
    private static readonly string[] ImageExtensions = [".png", ".jpg", ".jpeg", ".webp"];

    /// <summary>
    /// The directory the user chose, or null when they closed the picker without choosing one.
    /// </summary>
    /// <exception cref="InvalidOperationException">The app has no window to show the picker over.</exception>
    public async Task<string?> ChooseDirectoryAsync()
    {
        FolderPicker picker = new FolderPicker(GetWindowId()) { SuggestedStartLocation = PickerLocationId.Downloads };

        PickFolderResult? directory = await picker.PickSingleFolderAsync();
        return directory?.Path;
    }

    /// <summary>
    /// The files the user chose, or none when they closed the picker without choosing any.
    /// </summary>
    /// <exception cref="InvalidOperationException">The app has no window to show the picker over.</exception>
    public async Task<IReadOnlyList<string>> ChooseFilesAsync()
    {
        FileOpenPicker picker = new FileOpenPicker(GetWindowId()) { SuggestedStartLocation = PickerLocationId.Downloads };
        picker.FileTypeFilter.Add("*");

        IReadOnlyList<PickFileResult> files = await picker.PickMultipleFilesAsync();

        IEnumerable<string> query =
            from file in files
            select file.Path;

        return query.ToList();
    }

    /// <summary>
    /// The image the user chose (PNG, JPEG or WebP), or null when they closed the picker without choosing one.
    /// </summary>
    /// <exception cref="InvalidOperationException">The app has no window to show the picker over.</exception>
    public async Task<string?> ChooseImageAsync()
    {
        FileOpenPicker picker = new FileOpenPicker(GetWindowId()) { SuggestedStartLocation = PickerLocationId.PicturesLibrary };
        foreach (string extension in ImageExtensions)
            picker.FileTypeFilter.Add(extension);

        PickFileResult? file = await picker.PickSingleFileAsync();
        return file?.Path;
    }

    // The picker has to be told which window it belongs to.
    private static WindowId GetWindowId()
    {
        Microsoft.UI.Xaml.Window window = Application.Current?.Windows.FirstOrDefault()?.Handler?.PlatformView as Microsoft.UI.Xaml.Window
            ?? throw new InvalidOperationException("The app has no window to show a picker over.");

        return window.AppWindow.Id;
    }
}
