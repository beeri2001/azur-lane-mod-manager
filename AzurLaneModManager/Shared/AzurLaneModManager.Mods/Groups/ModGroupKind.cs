namespace AzurLaneModManager.Mods.Groups;

/// <summary>
/// What a <see cref="ModGroup"/> is for.
/// Stored as a number in the catalog, so the existing values never change.
/// </summary>
public enum ModGroupKind
{
    #region Built in

    /// <summary>The user's favourite mods; every catalog has exactly one.</summary>
    Favourites = 10,

    #endregion

    #region Created by the user

    /// <summary>A group the user created and named; none can be created yet.</summary>
    Custom = 20,

    #endregion
}
