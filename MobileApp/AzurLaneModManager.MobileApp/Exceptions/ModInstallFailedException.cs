using AzurLaneModManager.Core.Mods;
using AzurLaneModManager.MobileApp.Services;

namespace AzurLaneModManager.MobileApp.Exceptions;

/// <summary>
/// Thrown by <see cref="ModInstaller.InstallAsync"/> when writing to the game failed, the operation was cancelled
/// partway, or whether Azur Lane is running could not be checked.
/// </summary>
public sealed class ModInstallFailedException : Exception
{
    public Mod Mod { get; }

    public ModInstallFailedException(Mod mod, Exception? innerException = null) : base($"Could not install '{mod.Name}'.", innerException)
    {
        Mod = mod;
    }
}
