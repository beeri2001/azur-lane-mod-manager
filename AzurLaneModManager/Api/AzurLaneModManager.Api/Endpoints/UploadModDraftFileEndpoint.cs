using AzurLaneModManager.Api.Drafts;
using AzurLaneModManager.ApiContract.Requests;
using AzurLaneModManager.Mods;
using Microsoft.AspNetCore.Http.Features;

namespace AzurLaneModManager.Api.Endpoints;

/// <summary>
/// Receives one of the files a draft announced, streamed as the request's body, and answers with its hash and length.
/// </summary>
public sealed class UploadModDraftFileEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapPut(UploadModDraftFileRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(Guid modId, string targetPath, HttpContext httpContext, ModDraftService drafts, CancellationToken cancellationToken)
    {
        // A mod's bundle files can be far larger than the server's default limit for a request body. Not every server has
        // such a limit (the in-process test server has none).
        IHttpMaxRequestBodySizeFeature? bodySizeLimit = httpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (bodySizeLimit is not null)
            bodySizeLimit.MaxRequestBodySize = null;

        try
        {
            ModDraftFile file = await drafts.SaveFileAsync(modId, targetPath, httpContext.Request.Body, cancellationToken);

            return TypedResults.Ok(file);
        }
        catch (ModDraftException exception)
        {
            return exception.ToResult();
        }
    }
}
