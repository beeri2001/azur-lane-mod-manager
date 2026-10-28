namespace AzurLaneModManager.Updates;

/// <summary>
/// Where the app's update check stands.
/// </summary>
public enum UpdateState
{
    #region Not checked yet

    /// <summary>
    /// The mod server was not found yet, so nobody could be asked.
    /// </summary>
    NotChecked = 10,

    Checking = 11,

    #endregion

    #region Checked

    UpToDate = 20,

    /// <summary>
    /// A newer release than this build is available (<see cref="UpdateStatus.Release"/>).
    /// </summary>
    NewerVersion = 21,

    /// <summary>
    /// The suite has no release yet.
    /// </summary>
    NoRelease = 22,

    /// <summary>
    /// A newer release than this build is available (<see cref="UpdateStatus.Release"/>), but the user chose to skip it.
    /// </summary>
    SkippedVersion = 23,

    #endregion

    #region Could not tell

    /// <summary>
    /// The mod server could not be asked, or it could not read the releases (GitHub could not be reached, or the
    /// repository is private).
    /// </summary>
    CouldNotCheck = 30,

    /// <summary>
    /// The release was found, but this build cannot be compared with it: it does not know its commit, GitHub does not know
    /// the commit, or it comes from another branch.
    /// </summary>
    NotComparable = 31

    #endregion
}
