using AzurLaneModManager.AzurLaneFiles.Exceptions;
using AzurLaneModManager.MobileApp.ModInstall;
using AzurLaneModManager.MobileApp.ModInstall.Exceptions;

namespace AzurLaneModManager.MobileApp.ViewModels;

public static class ModInstallExceptionExtensions
{
    /// <summary>
    /// Whether an install or uninstall by <see cref="ModInstaller"/> failed because the game's files could not be reached
    /// (Shizuku is not running, or has not granted permission). The user then needs the Shizuku form, not a message
    /// about the mod.
    /// </summary>
    public static bool IsGameFileAccessUnavailable(this Exception exception)
    {
        if (exception is not (ModInstallFailedException or ModUninstallFailedException))
            return false;

        return exception.InnerException is AzurLaneFileAccessUnavailableException;
    }
}
