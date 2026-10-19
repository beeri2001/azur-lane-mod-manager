namespace AzurLaneModManager.DesktopApp.ModEditing;

/// <summary>
/// One of the details of a mod that its details page edits (<see cref="EditedModDetails"/>).
/// </summary>
public enum ModDetailsField
{
    #region What the mod is

    Name = 10,

    CharacterOrShip = 11,

    Category = 12,

    SubCategory = 13,

    #endregion

    #region About the mod

    Description = 20,

    Authors = 21,

    Source = 22,

    Tags = 23

    #endregion
}
