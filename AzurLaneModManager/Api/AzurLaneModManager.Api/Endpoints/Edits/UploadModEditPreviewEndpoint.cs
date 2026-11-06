using AzurLaneModManager.Api.Edits;
using AzurLaneModManager.ApiContract.Requests.Edits;

namespace AzurLaneModManager.Api.Endpoints.Edits;

/// <summary>
/// Receives the new preview image (PNG or JPEG) of an edit that replaces it, streamed as the request's body.
/// </summary>
public sealed class UploadModEditPreviewEndpoint : ModEditEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapPut(UploadModEditPreviewRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(Guid modId, HttpContext httpContext, ModEditService edits, CancellationToken cancellationToken)
    {
        AllowAnyBodySize(httpContext);

        try
        {
            await edits.SavePreviewAsync(modId, httpContext.Request.Body, cancellationToken);

            return TypedResults.NoContent();
        }
        catch (ModEditException exception)
        {
            return Refuse(exception);
        }
    }
}
