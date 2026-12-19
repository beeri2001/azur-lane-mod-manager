using AzurLaneModManager.ApiContract.ModGroups;
using AzurLaneModManager.ApiContract.Requests.ModGroups;
using AzurLaneModManager.Mods.Data;
using AzurLaneModManager.Mods.Groups;

namespace AzurLaneModManager.Api.Endpoints.ModGroups;

/// <summary>
/// Adds mods to a group; 404 when there is no such group or mod, and 409 with the mods in the way when mods overlap that may not.
/// </summary>
public sealed class AddModsToGroupEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapPost(AddModsToGroupRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(Guid groupId, ModGroupAddition addition, ModGroupStore modGroupStore, CancellationToken cancellationToken)
    {
        ModGroupAddResult result = await modGroupStore.AddModsAsync(groupId, addition.ModIds, addition.ReplacedModIds, cancellationToken);

        return result.Change switch
        {
            ModGroupMemberChange.Done => TypedResults.NoContent(),
            ModGroupMemberChange.Overlaps => TypedResults.Conflict(CreateConflict(result)),
            _ => TypedResults.NotFound()
        };
    }

    private static ModGroupAddConflict CreateConflict(ModGroupAddResult result) =>
        new ModGroupAddConflict
        {
            OverlappingMemberIds = result.OverlappingMemberIds.ToList(),
            ClashingModIds = result.ClashingModIds.ToList()
        };
}
