using AzurLaneModManager.Events;

namespace AzurLaneModManager.ModGroups;

/// <summary>
/// The app's groups were read again, from the Api or from the app's own copy, so which mods are in them may have changed (<see cref="ModGroupService.Groups"/>).
/// </summary>
public sealed class ModGroupsChanged : AppEvent;
