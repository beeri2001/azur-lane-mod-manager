using AzurLaneModManager.Mods.Groups;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Clients;

/// <summary>
/// The mod server refused to commit an edit because the mod would change the same game files as other mods in a group that does not allow that.
/// The edit stays open, and can be committed with the overlaps the user agreed to (<see cref="ModEditClient"/>).
/// </summary>
public sealed class ModGroupOverlapException : Exception
{
    /// <summary>
    /// The mods that would have to leave each group.
    /// </summary>
    public IReadOnlyList<ModGroupOverlap> GroupOverlaps { get; }

    public ModGroupOverlapException(IReadOnlyList<ModGroupOverlap> groupOverlaps) : base("Other mods would have to leave a group for this edit.")
    {
        GroupOverlaps = groupOverlaps;
    }
}
