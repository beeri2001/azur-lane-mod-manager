namespace AzurLaneModManager.Mods.Groups;

/// <summary>
/// How adding mods to a group, or taking one out, went.
/// </summary>
public enum ModGroupMemberChange
{
    #region Done

    /// <summary>The mods are now in the group, or the mod is out of it, also when that was so already.</summary>
    Done = 10,

    #endregion

    #region Refused

    /// <summary>There is no group with that id.</summary>
    NoSuchGroup = 20,

    /// <summary>There is no mod with that id.</summary>
    NoSuchMod = 21,

    /// <summary>Mods change the same game file, which the group does not allow (<see cref="ModGroup.AllowsOverlappingMods"/>).</summary>
    Overlaps = 22,

    #endregion
}
