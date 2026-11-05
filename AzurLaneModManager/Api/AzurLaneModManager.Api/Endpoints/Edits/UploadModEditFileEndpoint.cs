using AzurLaneModManager.Api.Edits;
using AzurLaneModManager.ApiContract.Requests.Edits;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Edits;

namespace AzurLaneModManager.Api.Endpoints.Edits;

/// <summary>
/// Receives the new content of one of the files an edit announced, streamed as the request's body, and answers with its
/// hash and length.
/// </summary>
public sealed class UploadModEditFileEndpoint : ModEditEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapPut(UploadModEditFileRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(Guid modId, string targetPath, HttpContext httpContext, ModEditService edits, CancellationToken cancellationToken)
    {
        AllowAnyBodySize(httpContext);

        try
        {
            ModEditFile file = await edits.SaveFileAsync(modId, targetPath, httpContext.Request.Body, cancellationToken);

            return TypedResults.Ok(file);
        }
        catch (ModEditException exception)
        {
            return Refuse(exception);
        }
    }
}
