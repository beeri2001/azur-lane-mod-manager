using AzurLaneModManager.Mods.Groups;

namespace AzurLaneModManager.Mods.Edits;

/// <summary>
/// What the user agreed to when an edit is committed.
/// </summary>
public class ModEditCommit
{
    /// <summary>
    /// The mods that may leave their group because the edited mod now changes the same game files; empty when the user was not asked anything.
    /// </summary>
    public List<ModGroupOverlap> AgreedGroupOverlaps { get; set; } = [];
}
