namespace AzurLaneModManager.MobileApp.ModSync;

/// <summary>
/// What a sync's progress is about: the sync's operation and its groups in the progress service.
/// </summary>
public enum ModSyncProgressKind
{
    #region The whole sync

    /// <summary>
    /// The sync with the Api.
    /// </summary>
    Sync = 10,

    #endregion

    #region Its parts

    /// <summary>
    /// Fetching the Api's mod list.
    /// </summary>
    ModList = 20,

    /// <summary>
    /// Updating the phone's catalog to match the mod list.
    /// </summary>
    Catalog = 21,

    /// <summary>
    /// Downloading the previews and files the phone is missing, one step each.
    /// </summary>
    Downloads = 22

    #endregion
}
