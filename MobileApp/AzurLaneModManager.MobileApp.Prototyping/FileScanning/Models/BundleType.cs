namespace AzurLaneModManager.MobileApp.Prototyping.FileScanning.Models;

/// <summary>
/// Type of asset bundle, corresponding to directories in game asset files.
/// </summary>
public enum BundleType
{
    #region Character art

    /// <summary>Live2D animation models (moc3 format)</summary>
    Live2d = 10,

    /// <summary>Static artwork/painting</summary>
    Painting = 11,

    /// <summary>Dynamic Spine animation</summary>
    SpinePainting = 12,

    #endregion

    #region Icons

    /// <summary>Shipyard icon</summary>
    ShipyardIcon = 20

    #endregion
}
