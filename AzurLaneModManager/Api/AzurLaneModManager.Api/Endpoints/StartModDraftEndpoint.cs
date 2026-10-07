using AzurLaneModManager.Api.Drafts;
using AzurLaneModManager.ApiContract.Requests;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.Api.Endpoints;

/// <summary>
/// Starts a draft: takes the mod's metadata and the game paths of the files to expect, and answers 201 with the id the mod
/// will get (a plain GUID).
/// </summary>
public sealed class StartModDraftEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapPost(StartModDraftRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(ModDraftStart start, ModDraftService drafts, CancellationToken cancellationToken)
    {
        try
        {
            Guid modId = await drafts.StartAsync(start, cancellationToken);

            return TypedResults.Created($"/mods/{modId}/draft", modId);
        }
        catch (ModDraftException exception)
        {
            return exception.ToResult();
        }
    }
}
