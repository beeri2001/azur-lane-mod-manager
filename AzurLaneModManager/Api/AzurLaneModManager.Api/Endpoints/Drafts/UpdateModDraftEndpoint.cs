using AzurLaneModManager.Api.Drafts;
using AzurLaneModManager.ApiContract.Requests.Drafts;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;

namespace AzurLaneModManager.Api.Endpoints.Drafts;

/// <summary>
/// Changes the details of a draft that started already, taking them as a start does; what arrived for a file still
/// announced stays. Answers 204.
/// </summary>
public sealed class UpdateModDraftEndpoint : ModDraftEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapPut(UpdateModDraftRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(Guid modId, ModDraftStart start, ModDraftService drafts, CancellationToken cancellationToken)
    {
        try
        {
            await drafts.UpdateAsync(modId, start, cancellationToken);

            return TypedResults.NoContent();
        }
        catch (ModDraftException exception)
        {
            return Refuse(exception);
        }
    }
}
