namespace AzurLaneModManager.Api.FetchableResources;

/// <summary>
/// What fetching one resource did (<see cref="FetchableResourceClient.FetchAsync"/>).
/// </summary>
public enum FetchableResourceOutcome
{
    #region The file was fetched

    /// <summary>
    /// The file was another version, and its resource stored it.
    /// </summary>
    Updated = 10,

    /// <summary>
    /// The file was the version its resource holds already.
    /// </summary>
    AlreadyCurrent = 11,

    #endregion

    #region The file was not taken in; its resource keeps what it holds

    /// <summary>
    /// The address could not be reached, did not answer in time, or answered with an error.
    /// </summary>
    Unreachable = 20,

    /// <summary>
    /// The file is not what its resource takes in.
    /// </summary>
    NotValid = 21,

    /// <summary>
    /// The file is of a newer format than this build of its resource reads.
    /// </summary>
    TooNew = 22

    #endregion
}
