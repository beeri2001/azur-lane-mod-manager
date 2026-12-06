using AzurLaneModManager.Api.GameFileImport;
using AzurLaneModManager.ApiContract.GameFileImport;
using AzurLaneModManager.ApiContract.Requests.GameFileImport;

namespace AzurLaneModManager.Api.Endpoints.GameFileImport;

/// <summary>
/// Receives one game file the phone sends to import, streamed as the request's body, and answers with what was stored (<see cref="GameFileImportReceipt"/>).
/// </summary>
public sealed class UploadGameFileImportFileEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapPut(UploadGameFileImportFileRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(string targetPath, HttpContext httpContext, GameFileImportStorage storage, CancellationToken cancellationToken)
    {
        AllowAnyBodySize(httpContext);

        if (!storage.IsValidTargetPath(targetPath))
            return TypedResults.BadRequest();

        GameFileImportReceipt receipt = await storage.SaveAsync(targetPath, httpContext.Request.Body, cancellationToken);

        return TypedResults.Ok(receipt);
    }
}
