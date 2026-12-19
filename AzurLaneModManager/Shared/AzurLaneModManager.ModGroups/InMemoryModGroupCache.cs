using AzurLaneModManager.Mods.Groups;

namespace AzurLaneModManager.ModGroups;

/// <summary>
/// Keeps the groups while the app runs, for the desktop app, which reads the library from the Api each time.
/// </summary>
public sealed class InMemoryModGroupCache : IModGroupCache
{
    private volatile IReadOnlyList<ModGroup> _groups = [];

    public Task<IReadOnlyList<ModGroup>> GetGroupsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(_groups);

    public Task ReplaceGroupsAsync(IReadOnlyList<ModGroup> groups, CancellationToken cancellationToken = default)
    {
        _groups = groups;

        return Task.CompletedTask;
    }
}
