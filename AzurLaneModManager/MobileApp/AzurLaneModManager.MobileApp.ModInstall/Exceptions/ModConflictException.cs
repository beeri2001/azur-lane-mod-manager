using AzurLaneModManager.Mods;

namespace AzurLaneModManager.MobileApp.ModInstall.Exceptions;

/// <summary>
/// Thrown by <see cref="ModInstaller.InstallAsync"/> when a mod is in the way of another, and replacing what is in the way was not allowed: it replaces game files an
///  already-installed mod uses, or modded game files no library mod has (see <see cref="ModInstaller.FindUnknownModdedFilesAsync"/>).
/// </summary>
public sealed class ModConflictException : Exception
{
    public Mod Mod { get; }

    /// <summary>
    /// The installed mods that use the same game files; empty when only modded files no library mod has are in the way.
    /// </summary>
    public IReadOnlyList<Mod> Conflicts { get; }

    /// <summary>
    /// The target paths of the modded game files no library mod has that the install would overwrite; empty when only installed mods are in the way.
    /// </summary>
    public IReadOnlyList<string> UnknownModdedFiles { get; }

    public ModConflictException(Mod mod, IReadOnlyList<Mod> conflicts, IReadOnlyList<string> unknownModdedFiles)
        : base($"'{mod.Name}' replaces game files an installed mod already uses, or modded game files no library mod has.")
    {
        Mod = mod;
        Conflicts = conflicts;
        UnknownModdedFiles = unknownModdedFiles;
    }
}
