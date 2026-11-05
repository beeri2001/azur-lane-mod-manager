using AzurLaneModManager.Api.Edits;
using AzurLaneModManager.ApiContract.Requests.Edits;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Edits;

namespace AzurLaneModManager.Api.Endpoints.Edits;

/// <summary>
/// Receives the content of one of the unused files an edit announced, streamed as the request's body, and answers with its
/// hash and length.
/// </summary>
public sealed class UploadModEditUnusedFileEndpoint : ModEditEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapPut(UploadModEditUnusedFileRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(Guid modId, string path, HttpContext httpContext, ModEditService edits, CancellationToken cancellationToken)
    {
        AllowAnyBodySize(httpContext);

        try
        {
            ModEditUnusedFile file = await edits.SaveUnusedFileAsync(modId, path, httpContext.Request.Body, cancellationToken);

            return TypedResults.Ok(file);
        }
        catch (ModEditException exception)
        {
            return Refuse(exception);
        }
    }
}
