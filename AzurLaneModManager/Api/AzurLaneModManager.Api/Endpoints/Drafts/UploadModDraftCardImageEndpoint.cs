using AzurLaneModManager.Api.Drafts;
using AzurLaneModManager.ApiContract.Requests.Drafts;

namespace AzurLaneModManager.Api.Endpoints.Drafts;

/// <summary>
/// Receives the card image of a draft that announced one (PNG or JPEG), streamed as the request's body.
/// </summary>
public sealed class UploadModDraftCardImageEndpoint : ModDraftEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapPut(UploadModDraftCardImageRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(Guid modId, HttpContext httpContext, ModDraftService drafts, CancellationToken cancellationToken)
    {
        try
        {
            await drafts.SaveCardImageAsync(modId, httpContext.Request.Body, cancellationToken);

            return TypedResults.NoContent();
        }
        catch (ModDraftException exception)
        {
            return Refuse(exception);
        }
    }
}
