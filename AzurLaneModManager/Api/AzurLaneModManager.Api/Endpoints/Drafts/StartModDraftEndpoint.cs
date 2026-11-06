using AzurLaneModManager.Api.Drafts;
using AzurLaneModManager.ApiContract.Requests.Drafts;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;

namespace AzurLaneModManager.Api.Endpoints.Drafts;

/// <summary>
/// Starts a draft with the id the client chose for the mod: takes the mod's metadata and the game paths of the files to expect, and answers 201, or 200 when that
///  start arrived already.
/// </summary>
public sealed class StartModDraftEndpoint : ModDraftEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapPost(StartModDraftRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(Guid modId, ModDraftStart start, ModDraftService drafts, CancellationToken cancellationToken)
    {
        try
        {
            bool isNew = await drafts.StartAsync(modId, start, cancellationToken);

            return isNew ? TypedResults.Created($"/mods/{modId}/draft") : TypedResults.Ok();
        }
        catch (ModDraftException exception)
        {
            return Refuse(exception);
        }
    }
}
