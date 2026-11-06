using AzurLaneModManager.Api.Edits;
using AzurLaneModManager.ApiContract.Requests.Edits;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.Api.Endpoints.Edits;

/// <summary>
/// Finishes an edit: when everything announced has arrived, the mod is changed and answered with 200.
/// </summary>
public sealed class CommitModEditEndpoint : ModEditEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapPost(CommitModEditRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(Guid modId, ModEditService edits, CancellationToken cancellationToken)
    {
        try
        {
            Mod mod = await edits.CommitAsync(modId, cancellationToken);

            return TypedResults.Ok(mod);
        }
        catch (ModEditException exception)
        {
            return Refuse(exception);
        }
    }
}
