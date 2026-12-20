namespace AzurLaneModManager.MobileApp.ModInstall;

/// <summary>
/// What the progress of <see cref="ModInstaller"/> is about: its operations and their groups in the progress service.
/// </summary>
public enum ModInstallProgressKind
{
    #region Changing the game

    /// <summary>
    /// Installing a mod, one step per file; a conflict it replaces is a nested <see cref="Uninstall"/> group.
    /// </summary>
    Install = 10,

    /// <summary>
    /// Uninstalling a mod, one step per file.
    /// </summary>
    Uninstall = 11,

    /// <summary>
    /// Installing a group of mods, one step per mod.
    /// </summary>
    InstallGroup = 12,

    /// <summary>
    /// Uninstalling a group of mods, one step per mod.
    /// </summary>
    UninstallGroup = 13,

    #endregion

    #region Checking

    /// <summary>
    /// The check of the installed mods against the game's files, one step per mod.
    /// </summary>
    VerifyInstalled = 20

    #endregion
}
