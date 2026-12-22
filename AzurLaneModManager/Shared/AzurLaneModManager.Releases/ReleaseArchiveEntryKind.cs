namespace AzurLaneModManager.Releases;

/// <summary>
/// What an entry of a release's archive is.
/// </summary>
internal enum ReleaseArchiveEntryKind
{
    #region What a release holds

    File = 10,
    Directory = 11,

    #endregion

    #region What a release never holds

    /// <summary>
    /// A link or a device, which only a tar can hold.
    /// </summary>
    Other = 20

    #endregion
}
