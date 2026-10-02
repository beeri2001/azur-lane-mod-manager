namespace AzurLaneModManager.Importing.Planning;

/// <summary>
/// Why a proposed mod needs a manual review before it is uploaded.
/// </summary>
public enum ManualReviewReason
{
    #region The name

    /// <summary>
    /// The mod was split off a folder holding several skins, and is named after a game code.
    /// </summary>
    SplitFromDump = 10,

    /// <summary>
    /// Another proposed mod in the same plan has the same name.
    /// </summary>
    NameNotUnique = 11,

    #endregion

    #region The files

    /// <summary>
    /// At least one file has no known game folder, so its target path is still open.
    /// </summary>
    GameFolderUnknown = 20

    #endregion
}
