namespace AzurLaneModManager.DesktopApp.ModEditing.Details;

/// <summary>
/// One of the details of a mod that its details page edits (<see cref="EditedModDetails"/>), its files and preview among
/// them.
/// </summary>
public enum ModDetailsField
{
    #region What the mod is

    Name = 10,

    Ships = 11,

    Category = 12,

    SubCategory = 13,

    #endregion

    #region About the mod

    Description = 20,

    Authors = 21,

    Source = 22,

    Tags = 23,

    #endregion

    #region What the mod holds

    Files = 30,

    Preview = 31,

    UnusedFiles = 32

    #endregion
}
