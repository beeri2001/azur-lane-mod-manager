using AzurLaneModManager.ApiContract.Requests.ModGroups;
using AzurLaneModManager.Mods.Data;
using AzurLaneModManager.Mods.Groups;

namespace AzurLaneModManager.Api.Endpoints.ModGroups;

/// <summary>
/// Takes a mod out of a group; 404 when there is no such group.
/// </summary>
public sealed class RemoveModFromGroupEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapDelete(RemoveModFromGroupRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(Guid groupId, Guid modId, ModGroupStore modGroupStore, CancellationToken cancellationToken) =>
        await modGroupStore.RemoveModAsync(groupId, modId, cancellationToken) == ModGroupMemberChange.Done
            ? TypedResults.NoContent()
            : TypedResults.NotFound();
}
