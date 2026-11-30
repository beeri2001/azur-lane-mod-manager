namespace AzurLaneModManager.MobileApp.ModSync;

/// <summary>
/// Why a sync ended as <see cref="ModSyncState.Failed"/>.
/// </summary>
public enum ModSyncFailure
{
    #region Before the sync

    /// <summary>
    /// Discovery has not found the Api.
    /// </summary>
    NoApiFound = 10,

    #endregion

    #region The Api

    /// <summary>
    /// The Api could not be reached: no connection, or no answer in time.
    /// </summary>
    ApiUnreachable = 20,

    /// <summary>
    /// The Api answered with an error status.
    /// </summary>
    ApiError = 21,

    /// <summary>
    /// The Api's answer could not be read.
    /// </summary>
    InvalidAnswer = 22,

    /// <summary>
    /// The Api runs, but cannot open its catalog: the PC says why.
    /// </summary>
    ApiCatalogUnavailable = 23,

    #endregion

    #region The phone

    /// <summary>
    /// Writing on the phone failed.
    /// </summary>
    LocalStorageFailed = 30,

    /// <summary>
    /// The phone's catalog was left as it is, because it cannot be opened without losing what it holds (see <see cref="Databases.DatabaseRefusal"/>).
    /// </summary>
    PhoneCatalogRefused = 31,

    #endregion

    #region Ran to its end, but not completely

    /// <summary>
    /// The sync finished, but some files could not be downloaded; the next sync tries them again.
    /// </summary>
    FilesFailed = 40,

    /// <summary>
    /// The sync finished, but skipped some mods the Api's answer describes in a way the phone refuses (see <see cref="ModSyncResult.SkippedModCount"/>).
    /// Some files may have failed as well.
    /// </summary>
    ModsSkipped = 41,

    #endregion

    #region Anything else

    /// <summary>
    /// Something no other reason describes.
    /// </summary>
    Unexpected = 50

    #endregion
}
