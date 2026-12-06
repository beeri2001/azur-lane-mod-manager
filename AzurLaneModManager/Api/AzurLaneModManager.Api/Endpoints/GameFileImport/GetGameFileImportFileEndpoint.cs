using AzurLaneModManager.Api.GameFileImport;
using AzurLaneModManager.ApiContract.Requests.GameFileImport;

namespace AzurLaneModManager.Api.Endpoints.GameFileImport;

/// <summary>
/// The bytes of one file or reference file of the pending import, streamed (range requests are supported).
/// </summary>
public sealed class GetGameFileImportFileEndpoint : ApiEndpoint
{
    private const string BinaryContentType = "application/octet-stream";

    public override void Map(WebApplication app)
    {
        app.MapGet(GetGameFileImportFileRequest.Route, HandleFile);
        app.MapGet(GetGameFileImportReferenceRequest.Route, HandleReference);
    }

    private static IResult HandleFile(string targetPath, GameFileImportStorage storage) =>
        Find(storage.FindFile(targetPath, isReference: false));

    private static IResult HandleReference(string targetPath, GameFileImportStorage storage) =>
        Find(storage.FindFile(targetPath, isReference: true));

    private static IResult Find(string? path) =>
        path is null ? TypedResults.NotFound() : TypedResults.PhysicalFile(path, BinaryContentType, enableRangeProcessing: true);
}
