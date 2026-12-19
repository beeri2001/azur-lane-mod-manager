namespace AzurLaneModManager.ModGroups;

/// <summary>
/// How a change the user asked for ended (<see cref="ModGroupService"/>).
/// </summary>
public enum ModGroupChangeOutcome
{
    #region Done

    Done = 10,

    #endregion

    #region Refused by the Api

    /// <summary>
    /// Mods change the same game files, which the group does not allow; nothing changed.
    /// </summary>
    Overlaps = 20,

    /// <summary>
    /// The mod or the group is no longer on the Api.
    /// </summary>
    Gone = 21,

    #endregion

    #region Failed

    /// <summary>
    /// No Api is found, so nothing was asked.
    /// </summary>
    NotConnected = 30,

    /// <summary>
    /// The Api could not be reached, did not answer in time, or failed otherwise; the change may have been made all the same, which the next read shows.
    /// </summary>
    Failed = 31

    #endregion
}
