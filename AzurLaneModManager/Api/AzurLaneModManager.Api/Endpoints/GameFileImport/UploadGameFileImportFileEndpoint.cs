using AzurLaneModManager.Api.GameFileImport;
using AzurLaneModManager.ApiContract.GameFileImport;
using AzurLaneModManager.ApiContract.Requests.GameFileImport;

namespace AzurLaneModManager.Api.Endpoints.GameFileImport;

/// <summary>
/// Receives one game file the phone sends to import, or one reference file it sends with them (<see cref="GameFileImportFile.IsReference"/>), streamed as the
///  request's body, and answers with what was stored (<see cref="GameFileImportReceipt"/>).
/// </summary>
public sealed class UploadGameFileImportFileEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app)
    {
        app.MapPut(UploadGameFileImportFileRequest.Route, HandleFileAsync);
        app.MapPut(UploadGameFileImportReferenceRequest.Route, HandleReferenceAsync);
    }

    private static Task<IResult> HandleFileAsync(string targetPath, HttpContext httpContext, GameFileImportStorage storage, CancellationToken cancellationToken) =>
        SaveAsync(targetPath, isReference: false, httpContext, storage, cancellationToken);

    private static Task<IResult> HandleReferenceAsync(string targetPath, HttpContext httpContext, GameFileImportStorage storage, CancellationToken cancellationToken) =>
        SaveAsync(targetPath, isReference: true, httpContext, storage, cancellationToken);

    private static async Task<IResult> SaveAsync(string targetPath, bool isReference, HttpContext httpContext, GameFileImportStorage storage, CancellationToken cancellationToken)
    {
        AllowAnyBodySize(httpContext);

        if (!storage.IsValidTargetPath(targetPath))
            return TypedResults.BadRequest();

        GameFileImportReceipt receipt = await storage.SaveAsync(targetPath, isReference, httpContext.Request.Body, cancellationToken);

        return TypedResults.Ok(receipt);
    }
}
