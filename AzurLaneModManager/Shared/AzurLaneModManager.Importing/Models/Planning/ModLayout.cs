namespace AzurLaneModManager.Importing.Models.Planning;

/// <summary>
/// The layout a proposed mod was found in (see the importer design, "Why").
/// </summary>
public enum ModLayout
{
    #region A directory that is one mod

    /// <summary>
    /// A mod directory holding game directories, which hold the bundles.
    /// </summary>
    ModDirectory = 10,

    /// <summary>
    /// One variant of a mod: a directory inside a mod directory, holding game directories of its own.
    /// </summary>
    Variant = 11,

    #endregion

    #region A directory split into one mod per skin

    /// <summary>
    /// Bundles of one skin, taken from game directories that are not inside a mod directory.
    /// </summary>
    LooseGameDirectory = 20,

    /// <summary>
    /// Bundles of one skin, taken from a mod directory that holds the parts of several skins.
    /// </summary>
    MergedDump = 21,

    #endregion

    #region A single file

    /// <summary>
    /// A single bundle with no game directory around it.
    /// </summary>
    LooseBundle = 30,

    #endregion

    #region The suite's own format

    /// <summary>
    /// A mod directory with a metadata file (<see cref="Mods.MetadataFiles.ModMetadataFile"/>), as the desktop app exports a mod: the
    /// mod is what the file says.
    /// </summary>
    MetadataFile = 40

    #endregion
}
