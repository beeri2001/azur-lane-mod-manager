using AzurLaneModManager.Api.Drafts;
using AzurLaneModManager.ApiContract.Requests.Drafts;

namespace AzurLaneModManager.Api.Endpoints.Drafts;

/// <summary>
/// Gives a draft that was not committed up: what it received is deleted.
/// </summary>
public sealed class CancelModDraftEndpoint : ModDraftEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapDelete(CancelModDraftRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(Guid modId, ModDraftService drafts, CancellationToken cancellationToken)
    {
        try
        {
            await drafts.CancelAsync(modId, cancellationToken);

            return TypedResults.NoContent();
        }
        catch (ModDraftException exception)
        {
            return Refuse(exception);
        }
    }
}
