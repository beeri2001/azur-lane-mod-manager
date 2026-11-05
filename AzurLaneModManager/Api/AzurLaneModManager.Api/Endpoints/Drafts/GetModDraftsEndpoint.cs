using AzurLaneModManager.Api.Drafts;
using AzurLaneModManager.ApiContract.Requests.Drafts;

namespace AzurLaneModManager.Api.Endpoints.Drafts;

/// <summary>
/// The drafts that were started and not committed yet, with what has arrived, so a client can find a draft again and carry
/// on with the files that are still missing.
/// </summary>
public sealed class GetModDraftsEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapGet(GetModDraftsRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(ModDraftService drafts, CancellationToken cancellationToken) =>
        TypedResults.Ok(await drafts.GetDraftsAsync(cancellationToken));
}
