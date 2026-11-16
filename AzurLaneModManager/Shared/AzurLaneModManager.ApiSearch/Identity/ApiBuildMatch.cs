namespace AzurLaneModManager.ApiSearch.Identity;

/// <summary>
/// How the Api's build compares with the app's, by the commit each was built from.
/// </summary>
public enum ApiBuildMatch
{
    #region It answered

    /// <summary>
    /// The same commit, or one of the two does not know its commit (a build created outside a git repository), so they cannot be told apart.
    /// </summary>
    SameBuild = 10,

    /// <summary>
    /// Another commit, or an Api from before builds were compared (it does not know the question).
    /// </summary>
    OtherBuild = 11,

    #endregion

    #region It did not answer

    /// <summary>
    /// No answer in time.
    /// </summary>
    NoAnswer = 20

    #endregion
}
