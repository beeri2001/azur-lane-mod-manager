namespace AzurLaneModManager.Api.Edits;

/// <summary>
/// Why <see cref="ModEditService"/> refused a request of an edit (<see cref="ModEditException.Refusal"/>).
/// </summary>
public enum ModEditRefusal
{
    #region What was sent

    MissingName = 10,

    MissingCategory = 11,

    /// <summary>
    /// The change of the preview or of the card image is not one of the known changes.
    /// </summary>
    UnknownImageChange = 12,

    /// <summary>
    /// The preview's placement is missing or outside its limits.
    /// </summary>
    PlacementOutOfLimits = 13,

    /// <summary>
    /// A new card image without a preview afterwards, which it is created from.
    /// </summary>
    CardImageWithoutPreview = 14,

    /// <summary>
    /// The mod would have no files: a mod needs at least one.
    /// </summary>
    NoFiles = 15,

    /// <summary>
    /// An uploaded file's path is not a game path, or an uploaded unused file's path would leave its directory.
    /// </summary>
    InvalidPath = 16,

    /// <summary>
    /// A path is uploaded, kept or removed twice.
    /// </summary>
    AnnouncedTwice = 17,

    /// <summary>
    /// A path is both kept and uploaded, or both removed and uploaded.
    /// </summary>
    ContradictoryPaths = 18,

    /// <summary>
    /// A kept path is not one of the mod's files, or a removed path not one of its unused files.
    /// </summary>
    NotInMod = 19,

    /// <summary>
    /// A file, an unused file, a preview or a card image arrived that the edit does not upload.
    /// </summary>
    NotAnnounced = 20,

    /// <summary>
    /// The preview or the card image is not a PNG or a JPEG.
    /// </summary>
    InvalidImage = 21,

    #endregion

    #region The mod and its edit

    /// <summary>
    /// There is no such mod, also when it was deleted while it was being edited.
    /// </summary>
    ModNotFound = 30,

    /// <summary>
    /// The mod is not being edited: the edit was committed or cancelled, or the Api restarted.
    /// </summary>
    NotEdited = 31,

    AlreadyEdited = 32,

    /// <summary>
    /// The edit is being committed, or (when cancelling) a file of it is being received.
    /// </summary>
    Busy = 33,

    /// <summary>
    /// A file of the edit is still being received, so it cannot be committed yet.
    /// </summary>
    FileArriving = 34,

    /// <summary>
    /// An uploaded file, unused file, preview or card image has not arrived.
    /// </summary>
    Incomplete = 35,

    /// <summary>
    /// The mod's files, what the edit received, or what an earlier edit left could not be changed or deleted (a file in use, for example).
    /// The edit stays, so the request can be sent again.
    /// </summary>
    FilesInUse = 36,

    #endregion

    #region The catalog and the library

    /// <summary>
    /// Another mod or a draft has the name, also one added in the meantime.
    /// </summary>
    NameTaken = 40,

    /// <summary>
    /// The library has a directory for the new name already (a leftover, to be deleted first).
    /// </summary>
    DirectoryTaken = 41,

    /// <summary>
    /// The mod would change the same game files as other mods in a group that does not allow that, and the user has not agreed that they leave it.
    /// </summary>
    OverlapsInGroup = 42

    #endregion
}
