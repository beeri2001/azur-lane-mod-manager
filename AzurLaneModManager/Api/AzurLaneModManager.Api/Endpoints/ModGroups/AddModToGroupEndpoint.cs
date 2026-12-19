using AzurLaneModManager.ApiContract.Requests.ModGroups;
using AzurLaneModManager.Mods.Data;
using AzurLaneModManager.Mods.Groups;

namespace AzurLaneModManager.Api.Endpoints.ModGroups;

/// <summary>
/// Adds a mod to a group; 404 when there is no such group or mod.
/// </summary>
public sealed class AddModToGroupEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapPut(AddModToGroupRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(Guid groupId, Guid modId, ModGroupStore modGroupStore, CancellationToken cancellationToken) =>
        await modGroupStore.AddModAsync(groupId, modId, cancellationToken) == ModGroupMemberChange.Done
            ? TypedResults.NoContent()
            : TypedResults.NotFound();
}
