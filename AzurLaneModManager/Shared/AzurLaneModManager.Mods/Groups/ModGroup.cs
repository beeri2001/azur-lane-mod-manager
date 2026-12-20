namespace AzurLaneModManager.Mods.Groups;

/// <summary>
/// A set of mods the user keeps together, for example their favourites, to find them and to install or uninstall them at once.
/// Groups are kept by the Api and shared by the apps; a group only lists mods, and says nothing about which are installed.
/// </summary>
public class ModGroup
{
    public Guid Id { get; set; }

    /// <summary>
    /// The group's name, as the apps show it.
    /// </summary>
    public string Name { get; set; } = "";

    /// <summary>
    /// What the group is for, which the apps go by to find a built-in group such as the favourites.
    /// </summary>
    public ModGroupKind Kind { get; set; }

    /// <summary>
    /// Whether mods in the group may change the same game files.
    /// When they may not, as in the favourites, all of them can be installed together.
    /// </summary>
    public bool AllowsOverlappingMods { get; set; }

    /// <summary>
    /// The mods in the group.
    /// </summary>
    public List<ModGroupMember> Members { get; set; } = [];
}
