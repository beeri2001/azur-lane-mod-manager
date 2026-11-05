namespace AzurLaneModManager.Api.Drafts;

/// <summary>
/// Why <see cref="ModDraftService"/> refused a request of a draft (<see cref="ModDraftException.Refusal"/>).
/// </summary>
public enum ModDraftRefusal
{
    #region What was sent

    /// <summary>
    /// The mod's id is empty.
    /// </summary>
    MissingId = 10,

    MissingName = 11,

    MissingCategory = 12,

    /// <summary>
    /// The mod has no files: a mod needs at least one.
    /// </summary>
    NoFiles = 13,

    /// <summary>
    /// A card image is announced without a preview, which it is created from.
    /// </summary>
    CardImageWithoutPreview = 14,

    /// <summary>
    /// The preview's placement is outside its limits.
    /// </summary>
    PlacementOutOfLimits = 15,

    /// <summary>
    /// A file's path is not a game path, or an unused file's path would leave its directory.
    /// </summary>
    InvalidPath = 16,

    /// <summary>
    /// A file or an unused file is announced twice.
    /// </summary>
    AnnouncedTwice = 17,

    /// <summary>
    /// A file, an unused file, the preview or the card image arrived that the draft did not announce.
    /// </summary>
    NotAnnounced = 18,

    /// <summary>
    /// The preview or the card image is not a PNG or a JPEG.
    /// </summary>
    InvalidImage = 19,

    #endregion

    #region The draft

    /// <summary>
    /// There is no such draft: it was committed or cancelled, also while a file of it arrived.
    /// </summary>
    NotFound = 20,

    /// <summary>
    /// The draft is being committed or its details are being changed, or (when cancelling) a file of it is being
    /// received.
    /// </summary>
    Busy = 21,

    /// <summary>
    /// A file of the draft is still being received, so it cannot be committed or changed yet.
    /// </summary>
    FileArriving = 22,

    /// <summary>
    /// An announced file, unused file, preview or card image has not arrived.
    /// </summary>
    Incomplete = 23,

    /// <summary>
    /// The library misses something that arrived: a change of the draft's details failed halfway. Sending the change
    /// again finishes it.
    /// </summary>
    MissingFromLibrary = 24,

    /// <summary>
    /// What the draft received could not be changed or deleted (a file in use, for example).
    /// </summary>
    FilesInUse = 25,

    #endregion

    #region The catalog and the library

    /// <summary>
    /// The id is another draft's or a mod's.
    /// </summary>
    IdTaken = 30,

    /// <summary>
    /// A mod or another draft has the name, also one added in the meantime.
    /// </summary>
    NameTaken = 31,

    /// <summary>
    /// The library has a directory for the new name already (a leftover, to be deleted first).
    /// </summary>
    DirectoryTaken = 32

    #endregion
}
