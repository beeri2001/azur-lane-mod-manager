namespace AzurLaneModManager.MobileApp.ModInstall;

/// <summary>
/// What in the game an install may replace.
/// </summary>
public enum ModInstallReplacement
{
    #region Nothing

    /// <summary>
    /// Nothing: the install stops when a mod or a modded game file is in the way.
    /// </summary>
    Nothing = 10,

    #endregion

    #region What is in the way

    /// <summary>
    /// The installed mods that replace the same game files, which the library can install again.
    /// The install stops for a modded game file no library mod has.
    /// </summary>
    InstalledMods = 20,

    /// <summary>
    /// The installed mods that replace the same game files, and the modded game files no library mod has, which cannot be brought back.
    /// </summary>
    InstalledModsAndUnknownModdedFiles = 21

    #endregion
}
