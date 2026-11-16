using AzurLaneModManager.Mods.Files;

namespace AzurLaneModManager.Mods.Install;

/// <summary>
/// What state a mod's installation is really in.
/// This is entirely the phone's own: the Api and the desktop app have no say over which mods are installed, and never read or change it.
/// </summary>
public class ModInstallState
{
    public Guid ModId { get; set; }

    /// <summary>
    /// What the phone has confirmed is really there.
    /// Only the phone changes this.
    /// </summary>
    public ModInstallStatus Status { get; set; }

    /// <summary>
    /// The files the last install wrote into the game; empty while nothing of the mod is installed.
    /// </summary>
    public List<InstalledModFile> Files { get; set; } = [];

    /// <summary>
    /// Whether the mod server no longer has the mod, while some of it may still be in the game.
    /// The phone keeps such a mod until it is uninstalled, as uninstalling is the only way to take its files out of the game.
    /// </summary>
    public bool IsDeletedOnModServer { get; set; }

    /// <summary>
    /// Whether the mod is installed, but its files changed since (an edit on the Api, brought over by a sync): the game still has the version that was installed.
    /// An edit of only the mod's details does not count.
    /// </summary>
    public bool IsOutdatedFor(IReadOnlyCollection<ModFile> currentFiles)
    {
        if (Status != ModInstallStatus.Installed || Files.Count == 0)
            return false;

        if (Files.Count != currentFiles.Count)
            return true;

        return !currentFiles.All(IsInstalledAsItIs);

        bool IsInstalledAsItIs(ModFile file) =>
            Files.Any(installedFile => installedFile.TargetPath == file.TargetPath && string.Equals(installedFile.ContentHash, file.ContentHash, StringComparison.OrdinalIgnoreCase));
    }
}
