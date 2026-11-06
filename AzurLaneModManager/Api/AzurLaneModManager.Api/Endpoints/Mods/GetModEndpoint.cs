using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Data;

namespace AzurLaneModManager.Api.Endpoints.Mods;

/// <summary>
/// One mod's metadata.
/// </summary>
public sealed class GetModEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapGet(GetModRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(Guid modId, ModCatalogStore modCatalogStore, CancellationToken cancellationToken)
    {
        Mod? mod = await modCatalogStore.GetModAsync(modId, cancellationToken);

        return mod is null ? TypedResults.NotFound() : TypedResults.Ok(mod);
    }
}
