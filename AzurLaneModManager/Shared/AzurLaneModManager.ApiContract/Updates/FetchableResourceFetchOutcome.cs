namespace AzurLaneModManager.ApiContract.Updates;

/// <summary>
/// How the mod server's last fetch of a fetchable resource ended (<see cref="FetchableResourceFetch"/>).
/// </summary>
public enum FetchableResourceFetchOutcome
{
    #region The file was fetched

    /// <summary>
    /// The file was another version, and the mod server holds it now.
    /// </summary>
    Updated = 10,

    /// <summary>
    /// The file was the version the mod server held already.
    /// </summary>
    AlreadyCurrent = 11,

    #endregion

    #region The file was not taken in; the mod server keeps what it holds

    /// <summary>
    /// The address could not be reached, did not answer in time, or answered with an error.
    /// </summary>
    Unreachable = 20,

    /// <summary>
    /// The file is not what the resource takes in.
    /// </summary>
    NotValid = 21,

    /// <summary>
    /// The file is of a newer format than this version of the mod server reads.
    /// </summary>
    TooNew = 22,

    #endregion

    #region Taking the file in failed

    /// <summary>
    /// The mod server could not take the file in, such as when the resource's database cannot be used.
    /// </summary>
    Failed = 30

    #endregion
}
