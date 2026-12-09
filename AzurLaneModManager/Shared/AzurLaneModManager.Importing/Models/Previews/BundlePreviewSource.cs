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
    /// The painting the mod's own layout puts together from the layers the mod brings; the others are left out.
    /// </summary>
    PresentLayers = 13,

    /// <summary>
    /// The painting the game's own layout (a reference file the phone sent with the mod's layers) puts together from the layers the mod brings; the others are left
    ///  out.
    /// </summary>
    ReferencePainting = 12,

    /// <summary>
    /// The largest of the painting's layers the mod brings, alone: no layout, the mod's own or a reference, puts them together.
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
    LoadingBackground = 21,

    /// <summary>
    /// A faction loading screen (newloading), put together from its prefab as the game shows it.
    /// </summary>
    FactionLoadingScreen = 22

    #endregion
}
