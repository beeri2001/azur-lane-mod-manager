namespace AzurLaneModManager.Importing.Models.Planning;

/// <summary>
/// The reason behind an <see cref="ImportIssue"/>.
/// </summary>
public enum ImportIssueReason
{
    #region Files that are not bundles

    /// <summary>
    /// A text note: a .txt, .ini or .md file.
    /// </summary>
    Note = 10,

    /// <summary>
    /// An archive (a .rar, .7z or .zip file); its contents are not read.
    /// </summary>
    Archive = 11,

    /// <summary>
    /// A file that is no bundle, image, note or archive.
    /// </summary>
    UnknownFileKind = 12,

    #endregion

    #region Images

    /// <summary>
    /// An image in a mod directory that another image beat as the preview.
    /// </summary>
    NonPrimaryPreview = 20,

    /// <summary>
    /// An image inside a game directory, for example a screenshot.
    /// </summary>
    ImageInGameDirectory = 21,

    #endregion

    #region Directories that hold no mod

    /// <summary>
    /// A directory without any files.
    /// </summary>
    EmptyDirectory = 30,

    /// <summary>
    /// A directory with files, but no bundle among them; also one inside a game directory, such as a directory of
    /// sprites extracted from a bundle.
    /// </summary>
    NoBundles = 31,

    #endregion

    #region Mods that break a rule

    /// <summary>
    /// A mod directory with a directory that holds bundles but is not a known game directory;
    /// <see cref="ImportIssue.Detail"/> is its name.
    /// </summary>
    UnknownGameDirectory = 40,

    /// <summary>
    /// A game directory holding a directory with bundles; <see cref="ImportIssue.Detail"/> is that directory's path
    /// within the mod directory.
    /// </summary>
    DirectoryInGameDirectory = 41,

    #endregion

    #region Mods in the suite's own format

    /// <summary>
    /// A file in a mod directory with a metadata file (<see cref="Mods.ModMetadataFile"/>) that the metadata file does
    /// not list.
    /// </summary>
    NotInMetadataFile = 50,

    /// <summary>
    /// A mod directory whose metadata file cannot be read, or is not the metadata file's JSON.
    /// </summary>
    MetadataFileUnreadable = 51,

    /// <summary>
    /// A mod directory whose metadata file has a format version this build does not know.
    /// </summary>
    MetadataFileVersionUnknown = 52,

    /// <summary>
    /// A mod directory whose metadata file lists its files or names its preview wrongly: no files, a path that is no
    /// game path or is listed twice, a preview that is no file name. <see cref="ImportIssue.Detail"/> is the path or name,
    /// when there is one.
    /// </summary>
    MetadataFileInvalid = 53,

    /// <summary>
    /// A mod directory none of whose files listed in its metadata file is there to be read.
    /// </summary>
    MetadataFileFilesMissing = 54

    #endregion
}
