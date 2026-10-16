using AzurLaneModManager.Api.Edits;
using AzurLaneModManager.ApiContract.Requests;
using AzurLaneModManager.Mods;
using Microsoft.AspNetCore.Http.Features;

namespace AzurLaneModManager.Api.Endpoints;

/// <summary>
/// Receives the new content of one of the files an edit announced, streamed as the request's body, and answers with its
/// hash and length.
/// </summary>
public sealed class UploadModEditFileEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapPut(UploadModEditFileRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(Guid modId, string targetPath, HttpContext httpContext, ModEditService edits, CancellationToken cancellationToken)
    {
        // A mod's bundle files can be far larger than the server's default limit for a request body. Not every server has
        // such a limit (the in-process test server has none).
        IHttpMaxRequestBodySizeFeature? bodySizeLimit = httpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (bodySizeLimit is not null)
            bodySizeLimit.MaxRequestBodySize = null;

        try
        {
            ModEditFile file = await edits.SaveFileAsync(modId, targetPath, httpContext.Request.Body, cancellationToken);

            return TypedResults.Ok(file);
        }
        catch (ModEditException exception)
        {
            return exception.ToResult();
        }
    }
}
