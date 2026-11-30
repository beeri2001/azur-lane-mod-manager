namespace AzurLaneModManager.Importing.Models.Previews;

/// <summary>
/// What a preview created from a mod's bundles (<see cref="BundlePreview"/>) shows, in the order they are tried.
/// </summary>
public enum BundlePreviewSource
{
    #region The painting

    /// <summary>
    /// The whole painting, its layers put together as the game shows them.
    /// </summary>
    WholePainting = 10,

    /// <summary>
    /// The largest of the painting's layers the mod brings, alone: the painting needs a layer the mod does not bring.
    /// </summary>
    PaintingLayer = 11,

    #endregion

    #region Other pictures

    /// <summary>
    /// The dock card (shipyardicon).
    /// </summary>
    DockCard = 20,

    /// <summary>
    /// The background of a loading or login screen (loadingbg), or the gallery's copy of a loading screen (gallerypic).
    /// </summary>
    LoadingBackground = 21

    #endregion
}
