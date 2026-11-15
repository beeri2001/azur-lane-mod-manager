namespace AzurLaneModManager.AzurLaneFiles.Processes;

/// <summary>
/// What Android's process dump says about the activities of an app's main process (see
/// <see cref="AndroidProcessDumpReader.ReadActivities"/>).
/// </summary>
public enum AppProcessActivities
{
    #region Read from the dump

    /// <summary>
    /// The process has activities: the app is open, or minimised with its screens still there.
    /// </summary>
    HasActivities = 10,

    /// <summary>
    /// The process has no activities: Android started it in the background (for a broadcast or a scheduled job of the app's own) and the app was never opened in it.
    /// </summary>
    NoActivities = 11,

    #endregion

    #region Not read

    /// <summary>
    /// The dump has no entry for the app's main process in a form this reader knows.
    /// </summary>
    NotRecognised = 20

    #endregion
}
