namespace AzurLaneModManager.MobileApp.ModInstall;

/// <summary>
/// What <see cref="ModInstaller"/> is doing to a mod right now, reported through <see cref="ModInstallProgressChanged"/>.
/// Carries no wording or display decision of its own; those belong to whoever is watching (such as the MobileApp's ModListItem).
/// </summary>
public enum ModInstallActivity
{
    #region Idle

    /// <summary>Nothing is happening to the mod right now.</summary>
    None = 10,

    #endregion

    #region Busy

    /// <summary>The library's own check of an installed mod, run whenever it opens.</summary>
    Checking = 20,

    /// <summary>A failed install is deleting what it wrote.</summary>
    CleaningUp = 21

    #endregion
}
