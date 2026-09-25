namespace AzurLaneModManager.Core.Mods;

/// <summary>
/// What the phone has actually done with a mod's files (as opposed to what should be done).
/// </summary>
public enum ModInstallStatus
{
    /// <summary>None of the mod's files are installed.</summary>
    NotInstalled,

    /// <summary>All of the mod's files are installed.</summary>
    Installed,

    /// <summary>Only some of the mod's files were written, for example because the disk filled up.</summary>
    BrokenInstall,

    /// <summary>The mod was installed, but the game has since replaced one of its files (a game update).</summary>
    NoLongerApplied
}
