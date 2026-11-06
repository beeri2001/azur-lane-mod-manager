namespace AzurLaneModManager.Settings;

/// <summary>
/// Everything the apps remember on the device between runs.
/// A setting is on the device only: it is not in the mod catalog and is not synced with the Api.
/// </summary>
public enum Setting
{
    #region How the app looks

    /// <summary>
    /// The theme the user chose.
    /// </summary>
    Theme = 10,

    /// <summary>
    /// The size the user chose for the mod cards.
    /// </summary>
    ModCardSize = 11,

    #endregion

    #region The mod server

    /// <summary>
    /// The address of the mod server the user typed in.
    /// </summary>
    ApiAddress = 20,

    #endregion

    #region Exporting

    /// <summary>
    /// The directory the last export was saved to.
    /// </summary>
    ExportDirectory = 30,

    #endregion

    #region Updates

    /// <summary>
    /// The tag of the release the user chose to skip: the app does not call it a newer version.
    /// </summary>
    SkippedVersion = 40

    #endregion
}
