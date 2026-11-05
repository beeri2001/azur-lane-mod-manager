using AzurLaneModManager.Api.Drafts;
using AzurLaneModManager.ApiContract.Requests.Drafts;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;

namespace AzurLaneModManager.Api.Endpoints.Drafts;

/// <summary>
/// Receives one of the files a draft announced, streamed as the request's body, and answers with its hash and length.
/// </summary>
public sealed class UploadModDraftFileEndpoint : ModDraftEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapPut(UploadModDraftFileRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(Guid modId, string targetPath, HttpContext httpContext, ModDraftService drafts, CancellationToken cancellationToken)
    {
        AllowAnyBodySize(httpContext);

        try
        {
            ModDraftFile file = await drafts.SaveFileAsync(modId, targetPath, httpContext.Request.Body, cancellationToken);

            return TypedResults.Ok(file);
        }
        catch (ModDraftException exception)
        {
            return Refuse(exception);
        }
    }
}
