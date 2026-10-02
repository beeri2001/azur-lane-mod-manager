namespace AzurLaneModManager.Importing.Planning;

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
    /// An image in a mod folder that another image beat as the preview.
    /// </summary>
    NonPrimaryPreview = 20,

    /// <summary>
    /// An image inside a game folder, for example a screenshot.
    /// </summary>
    ImageInGameFolder = 21,

    /// <summary>
    /// A Texture2D folder of sprites extracted from a bundle.
    /// </summary>
    ExtractedSprites = 22,

    #endregion

    #region Folders that hold no mod

    /// <summary>
    /// A folder without any files.
    /// </summary>
    EmptyFolder = 30,

    /// <summary>
    /// A folder with files, but no bundle among them.
    /// </summary>
    NoBundles = 31,

    #endregion

    #region Mods that break a rule

    /// <summary>
    /// A mod folder with a folder that is not a known game folder; <see cref="ImportIssue.Detail"/> is its name.
    /// </summary>
    UnknownGameFolder = 40,

    /// <summary>
    /// A game folder holding a folder other than Texture2D.
    /// </summary>
    FolderInGameFolder = 41

    #endregion
}
