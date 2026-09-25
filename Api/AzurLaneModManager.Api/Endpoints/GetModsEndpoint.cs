using AzurLaneModManager.Core.Requests;
using AzurLaneModManager.Data;

namespace AzurLaneModManager.Api.Endpoints;

/// <summary>
/// The whole catalog: every mod's metadata, without file bytes.
/// </summary>
public sealed class GetModsEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app)
    {
        app.MapGet(GetModsRequest.Route, HandleAsync);
    }

    private static async Task<IResult> HandleAsync(ModCatalogStore modCatalogStore, CancellationToken cancellationToken)
    {
        return TypedResults.Ok(await modCatalogStore.GetModsAsync(cancellationToken));
    }
}
