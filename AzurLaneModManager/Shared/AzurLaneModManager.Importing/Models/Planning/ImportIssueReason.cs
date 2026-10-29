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
    MetadataFileFilesMissing = 54,

    /// <summary>
    /// A file in the unused directory of a mod directory with a metadata file, which the metadata file lists as one of the
    /// mod's unused files: it comes back as one (<see cref="ProposedMod.UnusedFilePaths"/>), never installed.
    /// </summary>
    UnusedInMetadataFile = 55,

    #endregion

    #region Files of a mod that cannot be one of its game files

    /// <summary>
    /// A file of a mod that is not a Unity bundle; the mod is proposed without it.
    /// </summary>
    NotUnityBundle = 60,

    /// <summary>
    /// A file of a mod that starts as a Unity bundle, but cannot be read as one (cut short, or changed by hand), or does
    /// not name its game path; the mod is proposed without it.
    /// </summary>
    DamagedBundle = 61,

    /// <summary>
    /// A file of a mod that could not be opened; the mod is proposed without it.
    /// </summary>
    UnreadableFile = 62,

    /// <summary>
    /// A file of a mod whose bundle names the same game path as another file of the mod, which is named for that game
    /// path where this one is not, or comes first by its path;
    /// the mod is proposed without it. <see cref="ImportIssue.Detail"/> is the game directory and file name both name
    /// ("painting/beierfasite_2").
    /// </summary>
    SameGamePath = 63,

    /// <summary>
    /// The preview of a mod whose files were all left out, so it is not proposed.
    /// </summary>
    PreviewWithoutMod = 64,

    /// <summary>
    /// A file of a mod whose game path no type of mod claims yet (a background in "bg", for example); the mod is
    /// proposed without it. <see cref="ImportIssue.Detail"/> is the game directory and file name its bundle names
    /// ("bg/bg_10").
    /// </summary>
    UnsupportedKind = 65

    #endregion
}
