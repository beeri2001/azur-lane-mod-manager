using Windows.Storage;
using Windows.Storage.Pickers;

namespace AzurLaneModManager.DesktopApp.Services;

/// <summary>
/// Asks the user for a directory or a file with Windows' own pickers, over the app's window.
/// </summary>
public sealed class PathPicker
{
    /// <summary>
    /// The directory the user chose, or null when they closed the picker without choosing one.
    /// </summary>
    /// <exception cref="InvalidOperationException">The app has no window to show the picker over.</exception>
    public async Task<string?> ChooseDirectoryAsync()
    {
        FolderPicker picker = new FolderPicker { SuggestedStartLocation = PickerLocationId.Downloads };
        picker.FileTypeFilter.Add("*");
        WinRT.Interop.InitializeWithWindow.Initialize(picker, GetWindowHandle());

        StorageFolder? directory = await picker.PickSingleFolderAsync();
        return directory?.Path;
    }

    /// <summary>
    /// The file the user chose, or null when they closed the picker without choosing one.
    /// </summary>
    /// <exception cref="InvalidOperationException">The app has no window to show the picker over.</exception>
    public async Task<string?> ChooseFileAsync()
    {
        FileOpenPicker picker = new FileOpenPicker { SuggestedStartLocation = PickerLocationId.Downloads };
        picker.FileTypeFilter.Add("*");
        WinRT.Interop.InitializeWithWindow.Initialize(picker, GetWindowHandle());

        StorageFile? file = await picker.PickSingleFileAsync();
        return file?.Path;
    }

    // An unpackaged app's picker has to be told which window it belongs to.
    private static nint GetWindowHandle()
    {
        Microsoft.UI.Xaml.Window window = Application.Current?.Windows.FirstOrDefault()?.Handler?.PlatformView as Microsoft.UI.Xaml.Window
            ?? throw new InvalidOperationException("The app has no window to show a picker over.");

        return WinRT.Interop.WindowNative.GetWindowHandle(window);
    }
}
