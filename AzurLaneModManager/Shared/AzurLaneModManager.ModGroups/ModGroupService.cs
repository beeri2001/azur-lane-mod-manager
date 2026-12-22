using System.Net;
using System.Text.Json;
using AzurLaneModManager.ApiContract.ModGroups;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.Events;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Groups;

namespace AzurLaneModManager.ModGroups;

/// <summary>
/// The mod groups as the app knows them, and the user's changes to them.
/// The Api holds the groups: every change is made there, and the app then reads them again into its own copy (<see cref="IModGroupCache"/>).
/// Each time they were read it publishes <see cref="ModGroupsChanged"/>; <see cref="TryRefreshAsync"/> only when they changed.
/// </summary>
public sealed class ModGroupService
{
    private readonly ModGroupClient _client;
    private readonly IModGroupCache _cache;
    private readonly IApiDiscovery _apiDiscovery;
    private readonly IEventBus _eventBus;
    // One at a time: an answer read before another change was made would put the groups back to how they were.
    private readonly SemaphoreSlim _lock = new SemaphoreSlim(1, 1);
    private volatile IReadOnlyList<ModGroup> _groups = [];
    private volatile HashSet<Guid> _favouriteModIds = [];

    /// <summary>
    /// Every group with its members; empty until they were read once.
    /// </summary>
    public IReadOnlyList<ModGroup> Groups => _groups;

    /// <summary>
    /// The user's favourites, or null until the groups were read once.
    /// </summary>
    public ModGroup? Favourites => _groups.FirstOrDefault(modGroup => modGroup.Kind == ModGroupKind.Favourites);

    public ModGroupService(ModGroupClient client, IModGroupCache cache, IApiDiscovery apiDiscovery, IEventBus eventBus)
    {
        _client = client;
        _cache = cache;
        _apiDiscovery = apiDiscovery;
        _eventBus = eventBus;
    }

    public bool IsFavourite(Guid modId) =>
        _favouriteModIds.Contains(modId);

    /// <summary>
    /// Read the app's own copy of the groups, for when the Api is not found yet.
    /// </summary>
    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            await ShowCacheAsync(cancellationToken);
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>
    /// Read the groups from <paramref name="api"/> into the app's own copy.
    /// </summary>
    /// <exception cref="HttpRequestException">The Api could not be reached, or answered with an error.</exception>
    /// <exception cref="TaskCanceledException">The Api did not answer in time, or <paramref name="cancellationToken"/> was cancelled.</exception>
    /// <exception cref="JsonException">The answer was not a list of groups.</exception>
    public async Task RefreshAsync(DiscoveredApi api, CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            await ReadFromApiAsync(api, cancellationToken);
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>
    /// Read the groups again from the Api the app is connected to, for a change made on another device.
    /// What the app knows stays when there is no such Api, or it cannot be read.
    /// </summary>
    /// <returns>Whether the groups were read.</returns>
    public async Task<bool> TryRefreshAsync(CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            DiscoveredApi? api = _apiDiscovery.Api;
            if (api is null)
                return false;

            IReadOnlyList<ModGroup> groups = await ReadIntoCacheAsync(api, cancellationToken);
            if (!HasSameGroups(groups))
                Show(groups);

            return true;
        }
        catch (Exception exception) when (IsApiFailure(exception) && !cancellationToken.IsCancellationRequested)
        {
            return false;
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>
    /// Add mods to a group, all of them or none.
    /// When mods in the group change the same game files, nothing changes and the result names them, unless they are in <paramref name="replacedModIds"/>: the ones the
    ///  user agreed to lose.
    /// </summary>
    public Task<ModGroupChangeResult> AddModsAsync(
        Guid groupId, IReadOnlyList<Guid> modIds, IReadOnlyList<Guid> replacedModIds, CancellationToken cancellationToken = default)
    {
        return ChangeAsync(AddAsync, cancellationToken);

        async Task<ModGroupChangeResult> AddAsync(DiscoveredApi api)
        {
            ModGroupAddConflict? conflict = await _client.AddModsAsync(api, groupId, modIds, replacedModIds, cancellationToken);

            return conflict is null ? new ModGroupChangeResult(ModGroupChangeOutcome.Done) : await DescribeConflictAsync(api, conflict, cancellationToken);
        }
    }

    /// <summary>
    /// Take mods out of a group; a mod that is not in it is no problem.
    /// </summary>
    public Task<ModGroupChangeResult> RemoveModsAsync(Guid groupId, IReadOnlyList<Guid> modIds, CancellationToken cancellationToken = default)
    {
        return ChangeAsync(RemoveAsync, cancellationToken);

        async Task<ModGroupChangeResult> RemoveAsync(DiscoveredApi api)
        {
            foreach (Guid modId in modIds)
                await _client.RemoveModAsync(api, groupId, modId, cancellationToken);

            return new ModGroupChangeResult(ModGroupChangeOutcome.Done);
        }
    }

    // Makes the change on the Api, then reads the groups again, also when the change was refused or failed: the app's copy may be out of date, or part of the change made.
    private async Task<ModGroupChangeResult> ChangeAsync(Func<DiscoveredApi, Task<ModGroupChangeResult>> changeAsync, CancellationToken cancellationToken)
    {
        // A request to an Api that went away can take its whole time limit, and the user would see nothing until then; this check is short.
        // It comes before the lock, which another such request may hold just as long.
        await _apiDiscovery.CheckConnectionAsync();
        DiscoveredApi? api = _apiDiscovery.Api;
        if (api is null)
            return new ModGroupChangeResult(ModGroupChangeOutcome.NotConnected);

        await _lock.WaitAsync(cancellationToken);
        try
        {
            ModGroupChangeResult result = await ChangeOnApiAsync(api, changeAsync, cancellationToken);
            await ReadFromApiAsync(api, cancellationToken);

            return result;
        }
        catch (Exception exception) when (IsApiFailure(exception) && !cancellationToken.IsCancellationRequested)
        {
            return new ModGroupChangeResult(ModGroupChangeOutcome.Failed);
        }
        finally
        {
            _lock.Release();
        }
    }

    private static async Task<ModGroupChangeResult> ChangeOnApiAsync(DiscoveredApi api, Func<DiscoveredApi, Task<ModGroupChangeResult>> changeAsync, CancellationToken cancellationToken)
    {
        try
        {
            return await changeAsync(api);
        }
        catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            return new ModGroupChangeResult(ModGroupChangeOutcome.Gone);
        }
        catch (Exception exception) when (IsApiFailure(exception) && !cancellationToken.IsCancellationRequested)
        {
            return new ModGroupChangeResult(ModGroupChangeOutcome.Failed);
        }
    }

    private async Task<ModGroupChangeResult> DescribeConflictAsync(DiscoveredApi api, ModGroupAddConflict conflict, CancellationToken cancellationToken)
    {
        List<Guid> modIds = conflict.OverlappingMemberIds.Union(conflict.ClashingModIds).ToList();
        IReadOnlyList<Mod> mods = await _client.FindModsAsync(api, modIds, cancellationToken);
        IEnumerable<Mod> overlappingMembers =
            from mod in mods
            where conflict.OverlappingMemberIds.Contains(mod.Id)
            select mod;

        IEnumerable<Mod> clashingMods =
            from mod in mods
            where conflict.ClashingModIds.Contains(mod.Id)
            select mod;

        return new ModGroupChangeResult(ModGroupChangeOutcome.Overlaps, overlappingMembers.ToList(), clashingMods.ToList());
    }

    private async Task ReadFromApiAsync(DiscoveredApi api, CancellationToken cancellationToken) =>
        Show(await ReadIntoCacheAsync(api, cancellationToken));

    // Returns what the copy holds, not what the Api sent: the phone's leaves out the mods it does not have.
    private async Task<IReadOnlyList<ModGroup>> ReadIntoCacheAsync(DiscoveredApi api, CancellationToken cancellationToken)
    {
        IReadOnlyList<ModGroup> groups = await _client.GetGroupsAsync(api, cancellationToken);
        await _cache.ReplaceGroupsAsync(groups, cancellationToken);

        return await _cache.GetGroupsAsync(cancellationToken);
    }

    private async Task ShowCacheAsync(CancellationToken cancellationToken) =>
        Show(await _cache.GetGroupsAsync(cancellationToken));

    // Whether these are the groups the app shows already, with the same names and members, in any order.
    private bool HasSameGroups(IReadOnlyList<ModGroup> groups)
    {
        Dictionary<Guid, ModGroup> shownGroupsById = _groups.ToDictionary(modGroup => modGroup.Id);

        return groups.Count == shownGroupsById.Count && groups.All(IsShown);

        bool IsShown(ModGroup modGroup) =>
            shownGroupsById.TryGetValue(modGroup.Id, out ModGroup? shownGroup)
                && modGroup.Name == shownGroup.Name
                && GetMemberIds(modGroup).SetEquals(GetMemberIds(shownGroup));
    }

    private static HashSet<Guid> GetMemberIds(ModGroup modGroup) =>
        modGroup.Members.Select(member => member.ModId).ToHashSet();

    private void Show(IReadOnlyList<ModGroup> groups)
    {
        IEnumerable<Guid> favouriteIdQuery =
            from modGroup in groups
            where modGroup.Kind == ModGroupKind.Favourites
            from member in modGroup.Members
            select member.ModId;

        _favouriteModIds = favouriteIdQuery.ToHashSet();
        _groups = groups;
        _eventBus.Publish(new ModGroupsChanged());
    }

    // HttpIOException (an answer cut off) is no HttpRequestException, and Android reports some lost connections as a WebException.
    private static bool IsApiFailure(Exception exception) =>
        exception is HttpRequestException or HttpIOException or WebException or TaskCanceledException or JsonException;
}
