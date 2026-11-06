using AzurLaneModManager.Mods.Previews;

namespace AzurLaneModManager.Mods.MetadataFiles;

/// <summary>
/// What is wrong with a mod's metadata file, or with the directory it describes (<see cref="ModMetadataFileReader"/>).
/// The details themselves (a name, a known category) are checked as any proposed mod's are, by the import review.
/// </summary>
public enum ModMetadataFileProblem
{
    #region The file

    /// <summary>
    /// The file cannot be read, or is not the metadata file's JSON.
    /// </summary>
    Unreadable = 10,

    /// <summary>
    /// The file has a format version this build does not know.
    /// </summary>
    VersionUnknown = 11,

    /// <summary>
    /// The preview's placement is outside its limits (see <see cref="ModPreviewPlacement.IsWithinLimits"/>).
    /// </summary>
    PlacementOutOfLimits = 12,

    #endregion

    #region The game files

    /// <summary>
    /// The file lists no game files.
    /// </summary>
    NoFiles = 20,

    /// <summary>
    /// A game path that is not one (it would leave the mod's directory, for example).
    /// </summary>
    PathInvalid = 21,

    /// <summary>
    /// The same game path is listed twice.
    /// </summary>
    PathListedTwice = 22,

    /// <summary>
    /// A listed game file is not in the directory.
    /// </summary>
    FileMissing = 23,

    /// <summary>
    /// A listed game file has another size than the metadata file says.
    /// </summary>
    FileSizeWrong = 24,

    /// <summary>
    /// A listed game file has another hash than the metadata file says: it was changed.
    /// </summary>
    FileHashWrong = 25,

    /// <summary>
    /// A listed game file is there but cannot be read (in use, or not allowed).
    /// </summary>
    FileUnreadable = 26,

    #endregion

    #region The preview

    /// <summary>
    /// The named preview is not a plain file name in the mod's directory.
    /// </summary>
    PreviewNameInvalid = 30,

    /// <summary>
    /// The named preview is not in the directory.
    /// </summary>
    PreviewMissing = 31,

    #endregion

    #region The unused files

    /// <summary>
    /// An unused file's path that is not one (empty, or it would leave the unused directory).
    /// </summary>
    UnusedPathInvalid = 40,

    /// <summary>
    /// The same unused file's path is listed twice, letter case ignored.
    /// </summary>
    UnusedPathListedTwice = 41,

    #endregion
}
