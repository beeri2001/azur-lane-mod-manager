namespace AzurLaneModManager.Ships.Skins;

/// <summary>
/// Something the game says a <see cref="ShipSkin"/> has, from its list of tags for the skin.
/// Skins with one of the linked features can be listed under two painting keys (<see cref="ShipSkin.MainPaintingKey"/>).
/// </summary>
public enum ShipSkinFeature
{
    #region How the skin moves

    Live2D = 10,

    /// <summary>
    /// Live2D with more scenes, all under one painting key.
    /// </summary>
    Live2DPlus = 11,

    /// <summary>
    /// A Spine painting.
    /// </summary>
    Dynamic = 12,

    DynamicPlus = 13,

    #endregion

    #region What comes with the skin

    Background = 20,

    DynamicBackground = 21,

    Effect = 22,

    BackgroundMusic = 23,

    Light = 24,

    #endregion

    #region Linked: the skin has a second state

    /// <summary>
    /// The skin changes between two forms.
    /// </summary>
    DualForm = 30,

    DoubleVoice = 31,

    Asmr = 32

    #endregion
}
