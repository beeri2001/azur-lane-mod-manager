namespace AzurLaneModManager.Importing.Models.Reviewing;

/// <summary>
/// Something about a reviewed mod (<see cref="ReviewedMod"/>) that keeps it from being uploaded.
/// </summary>
public enum ModReviewProblem
{
    #region The name

    /// <summary>
    /// The mod has no name.
    /// </summary>
    NameMissing = 10,

    /// <summary>
    /// Another mod of this import that is imported too has the same name (letter case ignored).
    /// </summary>
    NameUsedTwice = 11,

    /// <summary>
    /// The mod server already has a mod, or an unfinished upload, with this name (letter case ignored).
    /// </summary>
    NameTaken = 12,

    #endregion

    #region The ships

    /// <summary>
    /// A skin needs its ship, and has none yet.
    /// </summary>
    ShipMissing = 30,

    /// <summary>
    /// A skin is for one ship, and has more.
    /// </summary>
    MoreThanOneShip = 31,

    #endregion

    #region What the user still has to look at

    /// <summary>
    /// The mod needs the user's check (<see cref="ReviewedMod.CheckReasons"/>: split from a dump, so its name is the
    /// game's code, some of its files were left out, or changed since it was exported), and they have not checked it yet.
    /// </summary>
    NotChecked = 40,

    #endregion

    #region What has to be fixed in the mod's directory

    /// <summary>
    /// The mod's directory holds stray files of another skin (<see cref="Planning.ProposedFile.IsOfOtherSkin"/>); the mod can only
    /// be imported once they are gone from it.
    /// </summary>
    FilesOfOtherSkin = 50

    #endregion
}
