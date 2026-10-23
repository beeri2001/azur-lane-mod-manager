namespace AzurLaneModManager.Api.Ships;

/// <summary>
/// What a fetch of the ship data did to the ship catalog (<see cref="ShipCatalogService.RefreshAsync"/>).
/// </summary>
public enum ShipDataRefreshOutcome
{
    #region The data was fetched

    /// <summary>
    /// The fetched data was another version, and replaced what the catalog held.
    /// </summary>
    Replaced = 10,

    /// <summary>
    /// The fetched data was the version the catalog holds already.
    /// </summary>
    AlreadyCurrent = 11,

    #endregion

    #region The data was not fetched; the catalog keeps what it holds

    /// <summary>
    /// The address could not be reached, did not answer in time, or answered with an error.
    /// </summary>
    Unreachable = 20,

    /// <summary>
    /// The file at the address is not ship data.
    /// </summary>
    NotShipData = 21

    #endregion
}
