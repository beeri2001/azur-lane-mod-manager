namespace AzurLaneModManager.Importing.Models.Planning;

/// <summary>
/// Why a proposed mod needs a manual review before it is uploaded.
/// </summary>
public enum ManualReviewReason
{
    #region The name

    /// <summary>
    /// The mod was split off a directory holding several skins, and its name is worked out from its bundles' names.
    /// </summary>
    SplitFromDump = 10,

    /// <summary>
    /// Another proposed mod in the same plan has the same name.
    /// </summary>
    NameNotUnique = 11,

    /// <summary>
    /// The mod was split off a mod whose files were of more than one type of mod, and is named after it with its type added; the mod it was split off keeps its name
    ///  and needs no review for it.
    /// </summary>
    SplitFromMixedTypeMod = 12,

    /// <summary>
    /// The mod's directory is named after its ship alone, like another proposed mod in the same plan, so its skin's name was added to its name (user, 2026-11-07).
    /// </summary>
    SkinNameAdded = 13,

    #endregion

    #region The files

    /// <summary>
    /// At least one of its files cannot be one of its game files (<see cref="ProposedMod.LeftOutFilePaths"/>); the mod is proposed without them.
    /// </summary>
    FilesLeftOut = 21,

    #endregion

    #region A mod in the suite's own format that changed since it was exported

    /// <summary>
    /// A file its metadata file lists is missing, or cannot be read; the mod is proposed without it.
    /// </summary>
    ListedFileMissing = 30,

    /// <summary>
    /// A file its metadata file lists has another size or hash: it changed, and is proposed as it is now.
    /// </summary>
    ListedFileChanged = 31,

    /// <summary>
    /// The preview its metadata file names is missing; the mod is proposed without one.
    /// </summary>
    PreviewMissing = 32,

    /// <summary>
    /// The preview's placement in its metadata file is outside its limits; the mod's preview is placed in the middle.
    /// </summary>
    PlacementOutOfLimits = 33,

    #endregion

    #region The type

    /// <summary>
    /// The mod is a character painting: none of its bundles is named after a skin of the game's ships.
    /// It may be the skin of a ship newer than the ships the importer knows.
    /// </summary>
    CharacterPainting = 40,

    #endregion

    #region The ships

    /// <summary>
    /// A skin in the suite's own format whose metadata file names no ship got the ship its bundles name instead.
    /// </summary>
    ShipFromBundles = 50

    #endregion
}
