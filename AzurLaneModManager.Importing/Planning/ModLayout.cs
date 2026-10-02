namespace AzurLaneModManager.Importing.Planning;

/// <summary>
/// The layout a proposed mod was found in (see the importer design, "Why").
/// </summary>
public enum ModLayout
{
    #region A folder that is one mod

    /// <summary>
    /// A mod folder holding game folders, which hold the bundles.
    /// </summary>
    ModFolder = 10,

    /// <summary>
    /// One variant of a mod: a folder inside a mod folder, holding game folders of its own.
    /// </summary>
    Variant = 11,

    #endregion

    #region A folder split into one mod per skin

    /// <summary>
    /// Bundles of one skin, taken from a game folder that is not inside a mod folder.
    /// </summary>
    LooseGameFolder = 20,

    /// <summary>
    /// Bundles of one skin, taken from a mod folder that holds the parts of several skins.
    /// </summary>
    MergedDump = 21,

    #endregion

    #region A single file

    /// <summary>
    /// A single bundle with no game folder around it.
    /// </summary>
    LooseBundle = 30

    #endregion
}
