using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.Mods.Data;

namespace AzurLaneModManager.Api.Endpoints.Mods;

/// <summary>
/// The whole catalog: every mod's metadata, without file bytes.
/// </summary>
public sealed class GetModsEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapGet(GetModsRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(ModCatalogStore modCatalogStore, CancellationToken cancellationToken) =>
        TypedResults.Ok(await modCatalogStore.GetModsAsync(cancellationToken));
}
