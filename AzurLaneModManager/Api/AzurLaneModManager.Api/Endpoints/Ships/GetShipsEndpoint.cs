using AzurLaneModManager.Api.Ships;
using AzurLaneModManager.ApiContract.Requests.Ships;

namespace AzurLaneModManager.Api.Endpoints.Ships;

/// <summary>
/// The game's ships with their skins, and which version of the ship data they are.
/// </summary>
public sealed class GetShipsEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapGet(GetShipsRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(ShipCatalogService shipCatalogService, CancellationToken cancellationToken) =>
        TypedResults.Ok(await shipCatalogService.GetAsync(cancellationToken));
}
