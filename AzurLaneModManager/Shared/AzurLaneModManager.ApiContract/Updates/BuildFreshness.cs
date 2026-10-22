namespace AzurLaneModManager.ApiContract.Updates;

/// <summary>
/// How a build compares with the latest release, by their commits.
/// </summary>
public enum BuildFreshness
{
    #region Known

    /// <summary>
    /// The build is the release, or newer than it (a development build that already has the release's commit).
    /// </summary>
    UpToDate = 10,

    /// <summary>
    /// The release has the build's commit and more after it: a newer version is available.
    /// </summary>
    Outdated = 11,

    #endregion

    #region Not known

    /// <summary>
    /// There is no release to compare with, the build does not know its commit, GitHub could not say, or the two went
    /// separate ways (a build from another branch).
    /// </summary>
    Unknown = 20

    #endregion
}
