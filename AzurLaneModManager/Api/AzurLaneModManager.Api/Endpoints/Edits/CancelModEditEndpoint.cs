using AzurLaneModManager.Api.Edits;
using AzurLaneModManager.ApiContract.Requests.Edits;

namespace AzurLaneModManager.Api.Endpoints.Edits;

/// <summary>
/// Gives an edit up: what it received is deleted, and the mod stays as it was.
/// </summary>
public sealed class CancelModEditEndpoint : ModEditEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapDelete(CancelModEditRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(Guid modId, ModEditService edits, CancellationToken cancellationToken)
    {
        try
        {
            await edits.CancelAsync(modId, cancellationToken);

            return TypedResults.NoContent();
        }
        catch (ModEditException exception)
        {
            return Refuse(exception);
        }
    }
}
