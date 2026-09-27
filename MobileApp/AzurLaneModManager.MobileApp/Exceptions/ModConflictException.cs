using AzurLaneModManager.Core.Mods;
using AzurLaneModManager.MobileApp.Services;

namespace AzurLaneModManager.MobileApp.Exceptions;

/// <summary>
/// Thrown by <see cref="ModInstaller.InstallAsync"/> when a mod replaces game files an already-installed mod uses,
/// and replacing that mod was not allowed.
/// </summary>
public sealed class ModConflictException : Exception
{
    public Mod Mod { get; }

    /// <summary>
    /// The installed mods that use the same game files.
    /// </summary>
    public IReadOnlyList<Mod> Conflicts { get; }

    public ModConflictException(Mod mod, IReadOnlyList<Mod> conflicts) : base($"'{mod.Name}' replaces game files an installed mod already uses.")
    {
        Mod = mod;
        Conflicts = conflicts;
    }
}
