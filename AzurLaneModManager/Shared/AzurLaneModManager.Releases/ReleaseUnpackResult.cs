namespace AzurLaneModManager.Releases;

/// <summary>
/// What <see cref="ReleaseZipUnpacker.Unpack"/> did with a program's part of the release zip.
/// </summary>
public enum ReleaseUnpackResult
{
    #region Unpacked

    Unpacked = 10,

    #endregion

    #region Refused: nothing is left in the update directory

    /// <summary>
    /// The zip has no launcher or no program file for the program.
    /// </summary>
    PartMissing = 20,

    /// <summary>
    /// An entry of the program's part would land outside its update directory.
    /// </summary>
    EntryOutsideDirectory = 21,

    /// <summary>
    /// The program's part is larger unpacked than the unpacker allows.
    /// </summary>
    TooLarge = 22,

    /// <summary>
    /// The file is not a zip, or an entry in it is damaged.
    /// </summary>
    Damaged = 23,

    #endregion

    #region Left alone: the update directory is as it was

    /// <summary>
    /// A swap of an earlier update was cut off, and its launcher has not finished or undone it yet (its journal is in the update directory).
    /// </summary>
    SwapNotFinished = 30

    #endregion
}
