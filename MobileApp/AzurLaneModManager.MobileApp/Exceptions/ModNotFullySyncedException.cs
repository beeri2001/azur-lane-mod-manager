using AzurLaneModManager.Core.Mods;
using AzurLaneModManager.MobileApp.Services;

namespace AzurLaneModManager.MobileApp.Exceptions;

/// <summary>
/// Thrown by <see cref="ModInstaller.InstallAsync"/> when a file of the mod is not completely on the phone yet.
/// </summary>
public sealed class ModNotFullySyncedException : Exception
{
    public Mod Mod { get; }

    public ModNotFullySyncedException(Mod mod) : base($"'{mod.Name}' is not completely on this phone yet.")
    {
        Mod = mod;
    }
}
