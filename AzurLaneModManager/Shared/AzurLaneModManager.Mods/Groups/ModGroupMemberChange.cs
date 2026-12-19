namespace AzurLaneModManager.Mods.Groups;

/// <summary>
/// How adding a mod to a group, or taking it out, went.
/// </summary>
public enum ModGroupMemberChange
{
    #region Done

    /// <summary>The mod is now in the group, or out of it, also when it already was before.</summary>
    Done = 10,

    #endregion

    #region Refused

    /// <summary>There is no group with that id.</summary>
    NoSuchGroup = 20,

    /// <summary>There is no mod with that id.</summary>
    NoSuchMod = 21,

    #endregion
}
