using AzurLaneModManager.Core.Mods;

namespace AzurLaneModManager.MobileApp.ModInstall.Exceptions;

/// <summary>
/// Thrown by <see cref="ModInstaller.UninstallAsync"/>, or by <see cref="ModInstaller.InstallAsync"/> while
/// uninstalling a conflicting mod first, when deleting from the game failed, the operation was cancelled partway,
/// or whether Azur Lane is running could not be checked.
/// </summary>
public sealed class ModUninstallFailedException : Exception
{
    public Mod Mod { get; }

    public ModUninstallFailedException(Mod mod, Exception? innerException = null) : base($"Could not uninstall '{mod.Name}'.", innerException)
    {
        Mod = mod;
    }
}
