namespace AzurLaneModManager.MobileApp.GameFileImport;

/// <summary>
/// Why a file in the game is not the game's own, by the game's hash lists.
/// </summary>
public enum UnknownGameFileReason
{
    #region Listed

    /// <summary>
    /// The hash lists name the file with another size.
    /// </summary>
    OtherSize = 10,

    #endregion

    #region Not listed

    /// <summary>
    /// The hash lists do not name the file at all.
    /// </summary>
    NotListed = 20

    #endregion
}
