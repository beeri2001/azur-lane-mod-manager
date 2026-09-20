namespace AzurLaneModManager.MobileApp.ShizukuAccess.Connection;

/// <summary>
/// What <see cref="ShizukuService.OpenShizuku"/> ended up opening.
/// </summary>
public enum ShizukuLaunchTarget
{
    /// <summary>Nothing could be opened.</summary>
    None,

    /// <summary>The Shizuku app itself.</summary>
    ShizukuApp,

    /// <summary>Shizuku's Play Store listing (Shizuku is not installed).</summary>
    PlayStore,

    /// <summary>Shizuku's GitHub releases page (Shizuku is not installed and there is no Play Store).</summary>
    GitHubReleases
}
