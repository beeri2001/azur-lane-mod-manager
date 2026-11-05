using AzurLaneModManager.Api.Drafts;
using AzurLaneModManager.ApiContract.Requests.Drafts;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.Api.Endpoints.Drafts;

/// <summary>
/// Finishes a draft: when every announced file has arrived, the mod is added to the catalog and answered with 201.
/// </summary>
public sealed class CommitModDraftEndpoint : ModDraftEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapPost(CommitModDraftRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(Guid modId, ModDraftService drafts, CancellationToken cancellationToken)
    {
        try
        {
            Mod mod = await drafts.CommitAsync(modId, cancellationToken);

            return TypedResults.Created($"/mods/{mod.Id}", mod);
        }
        catch (ModDraftException exception)
        {
            return Refuse(exception);
        }
    }
}
