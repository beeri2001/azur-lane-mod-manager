namespace AzurLaneModManager.MobileApp.Prototyping.FileScanning.Models;

/// <summary>
/// Type of asset bundle, corresponding to directories in game asset files.
/// </summary>
public enum BundleType
{
    /// <summary>Live2D animation models (moc3 format)</summary>
    Live2d,

    /// <summary>Static artwork/painting</summary>
    Painting,

    /// <summary>Dynamic Spine animation</summary>
    SpinePainting,

    /// <summary>Shipyard icon</summary>
    ShipyardIcon
}
