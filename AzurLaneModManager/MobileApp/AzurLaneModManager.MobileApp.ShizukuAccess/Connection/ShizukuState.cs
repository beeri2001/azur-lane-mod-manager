namespace AzurLaneModManager.MobileApp.ShizukuAccess.Connection;

/// <summary>
/// Where the Shizuku connection currently stands, from "nothing works yet" to "ready for privileged file access".
/// </summary>
public enum ShizukuState
{
    #region Not usable yet

    /// <summary>The Shizuku app is not installed.</summary>
    NotInstalled = 10,

    /// <summary>Shizuku is installed but its service is not running (the user has to tap Start in Shizuku).</summary>
    NotRunning = 11,

    /// <summary>Shizuku is running but this app has not been granted permission yet.</summary>
    PermissionRequired = 12,

    /// <summary>The user denied this app's permission request in Shizuku.</summary>
    PermissionDenied = 13,

    #endregion

    #region Usable

    /// <summary>Shizuku is running and this app has permission.</summary>
    Ready = 20

    #endregion
}
