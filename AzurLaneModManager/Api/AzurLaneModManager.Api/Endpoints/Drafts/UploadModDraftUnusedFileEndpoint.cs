using AzurLaneModManager.Api.Drafts;
using AzurLaneModManager.ApiContract.Requests.Drafts;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;

namespace AzurLaneModManager.Api.Endpoints.Drafts;

/// <summary>
/// Receives one of the unused files a draft announced, streamed as the request's body, and answers with its hash and
/// length.
/// </summary>
public sealed class UploadModDraftUnusedFileEndpoint : ModDraftEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapPut(UploadModDraftUnusedFileRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(Guid modId, string path, HttpContext httpContext, ModDraftService drafts, CancellationToken cancellationToken)
    {
        AllowAnyBodySize(httpContext);

        try
        {
            ModDraftUnusedFile file = await drafts.SaveUnusedFileAsync(modId, path, httpContext.Request.Body, cancellationToken);

            return TypedResults.Ok(file);
        }
        catch (ModDraftException exception)
        {
            return Refuse(exception);
        }
    }
}
