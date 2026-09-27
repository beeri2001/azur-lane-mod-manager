using AzurLaneModManager.Core.Mods;
using AzurLaneModManager.MobileApp.Services;

namespace AzurLaneModManager.MobileApp.Exceptions;

/// <summary>
/// Thrown by <see cref="ModInstaller.InstallAsync"/>/<see cref="ModInstaller.UninstallAsync"/> when the same mod (or
/// one it would replace) is already being installed or uninstalled.
/// </summary>
public sealed class ModBusyException : Exception
{
    public Mod Mod { get; }

    public ModBusyException(Mod mod) : base($"'{mod.Name}' is already being installed or uninstalled.")
    {
        Mod = mod;
    }
}
