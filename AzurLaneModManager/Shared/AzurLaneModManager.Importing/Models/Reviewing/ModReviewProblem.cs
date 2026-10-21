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

    #region The kind of mod

    /// <summary>
    /// The mod has no category yet.
    /// </summary>
    CategoryMissing = 20,

    /// <summary>
    /// The category is none of the known ones.
    /// </summary>
    CategoryUnknown = 21,

    /// <summary>
    /// A skin needs a subcategory (how it is animated).
    /// </summary>
    SubCategoryMissing = 22,

    /// <summary>
    /// The subcategory is not a skin's, or the category takes none.
    /// </summary>
    SubCategoryUnknown = 23,

    #endregion

    #region The files

    /// <summary>
    /// Some files have no game directory yet: one has to be chosen for them.
    /// </summary>
    GameDirectoryMissing = 30,

    /// <summary>
    /// Some files are not Unity bundles (<see cref="ReviewedMod.NotBundlePaths"/>), so not game files: an image or a
    /// note in a game directory, for example.
    /// </summary>
    FileNotBundle = 31,

    #endregion

    #region What the user still has to look at

    /// <summary>
    /// The mod needs the user's check (<see cref="ReviewedMod.CheckReasons"/>: split from a dump, so its name is the
    /// game's code, or changed since it was exported), and they have not checked it yet.
    /// </summary>
    NotChecked = 40

    #endregion
}
