namespace AzurLaneModManager.Mods.Validation;

/// <summary>
/// What keeps a mod's metadata from being valid, whichever way it reaches the mod server (an import, an edit; see
/// <see cref="ModMetadataValidator"/>).
/// </summary>
public enum ModMetadataProblem
{
    #region The name

    /// <summary>
    /// The mod has no name, or only spaces.
    /// </summary>
    NameMissing = 10,

    #endregion

    #region The ships

    /// <summary>
    /// A skin without its ship.
    /// </summary>
    ShipMissing = 30,

    /// <summary>
    /// A skin with more than one ship; it is for one.
    /// </summary>
    MoreThanOneShip = 31

    #endregion
}
