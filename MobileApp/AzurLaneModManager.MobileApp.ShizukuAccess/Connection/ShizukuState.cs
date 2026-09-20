namespace AzurLaneModManager.MobileApp.ShizukuAccess.Connection;

/// <summary>
/// Where the Shizuku connection currently stands, from "nothing works yet" to "ready for privileged file access".
/// </summary>
public enum ShizukuState
{
    /// <summary>The Shizuku app is not installed.</summary>
    NotInstalled,

    /// <summary>Shizuku is installed but its service is not running (the user has to tap Start in Shizuku).</summary>
    NotRunning,

    /// <summary>Shizuku is running but this app has not been granted permission yet.</summary>
    PermissionRequired,

    /// <summary>The user denied this app's permission request in Shizuku.</summary>
    PermissionDenied,

    /// <summary>Shizuku is running and this app has permission.</summary>
    Ready
}
