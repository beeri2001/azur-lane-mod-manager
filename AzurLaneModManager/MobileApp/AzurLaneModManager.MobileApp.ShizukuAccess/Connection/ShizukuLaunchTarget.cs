namespace AzurLaneModManager.MobileApp.ShizukuAccess.Connection;

/// <summary>
/// What <see cref="ShizukuService.OpenShizuku"/> ended up opening.
/// </summary>
public enum ShizukuLaunchTarget
{
    #region Nothing

    /// <summary>Nothing could be opened.</summary>
    None = 10,

    #endregion

    #region Shizuku itself

    /// <summary>The Shizuku app itself.</summary>
    ShizukuApp = 20,

    #endregion

    #region Where to get Shizuku

    /// <summary>Shizuku's Play Store listing (Shizuku is not installed).</summary>
    PlayStore = 30,

    /// <summary>Shizuku's GitHub releases page (Shizuku is not installed and there is no Play Store).</summary>
    GitHubReleases = 31

    #endregion
}
