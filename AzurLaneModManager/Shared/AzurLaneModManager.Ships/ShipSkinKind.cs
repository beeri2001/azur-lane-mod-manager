namespace AzurLaneModManager.Ships;

/// <summary>
/// What kind of look a <see cref="ShipSkin"/> is.
/// </summary>
public enum ShipSkinKind
{
    #region The game's looks of a ship

    /// <summary>
    /// The ship's own look, which every ship has.
    /// </summary>
    Default = 10,

    /// <summary>
    /// An alternate look.
    /// </summary>
    Skin = 11,

    /// <summary>
    /// The look the ship gets from an oath (wedding).
    /// </summary>
    Oath = 12,

    /// <summary>
    /// The look the ship gets from its retrofit.
    /// </summary>
    Retrofit = 13

    #endregion
}
