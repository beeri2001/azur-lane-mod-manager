namespace AzurLaneModManager.DesktopApp.Services;

/// <summary>
/// Opens a directory in Windows' Explorer.
/// </summary>
public sealed class DirectoryOpener
{
    /// <summary>
    /// Open <paramref name="directory"/> in a new Explorer window.
    /// Returns whether Windows opened it.
    /// </summary>
    public async Task<bool> OpenAsync(string directory) =>
        await Windows.System.Launcher.LaunchFolderPathAsync(directory);
}
