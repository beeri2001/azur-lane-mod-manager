namespace AzurLaneModManager.ApiContract.Updates;

/// <summary>
/// What the Api found when it looked for the suite's latest release on GitHub.
/// </summary>
public enum ReleaseLookup
{
    #region Found

    Found = 10,

    #endregion

    #region Not found

    /// <summary>
    /// The repository has no release yet.
    /// </summary>
    NoRelease = 20,

    /// <summary>
    /// GitHub could not be reached, did not answer as expected, or does not show the repository (it is private, or no
    /// repository is set).
    /// </summary>
    Unreachable = 21

    #endregion
}
