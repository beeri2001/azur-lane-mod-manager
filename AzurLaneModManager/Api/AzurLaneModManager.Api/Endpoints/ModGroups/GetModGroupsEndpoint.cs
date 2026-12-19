using AzurLaneModManager.ApiContract.Requests.ModGroups;
using AzurLaneModManager.Mods.Data;

namespace AzurLaneModManager.Api.Endpoints.ModGroups;

/// <summary>
/// Every mod group with its members.
/// </summary>
public sealed class GetModGroupsEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapGet(GetModGroupsRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(ModGroupStore modGroupStore, CancellationToken cancellationToken) =>
        TypedResults.Ok(await modGroupStore.GetGroupsAsync(cancellationToken));
}
