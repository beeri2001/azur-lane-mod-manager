using AzurLaneModManager.Api.Characters;
using AzurLaneModManager.ApiContract.Requests.Characters;

namespace AzurLaneModManager.Api.Endpoints.Characters;

/// <summary>
/// The game's characters that are not ships, with their paintings and outfits, and which version of the character data they are.
/// </summary>
public sealed class GetCharactersEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapGet(GetCharactersRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(CharacterCatalogService characterCatalogService, CancellationToken cancellationToken) =>
        TypedResults.Ok(await characterCatalogService.GetAsync(cancellationToken));
}
