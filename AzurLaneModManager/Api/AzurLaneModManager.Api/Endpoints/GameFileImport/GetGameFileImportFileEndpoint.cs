using AzurLaneModManager.Api.GameFileImport;
using AzurLaneModManager.ApiContract.Requests.GameFileImport;

namespace AzurLaneModManager.Api.Endpoints.GameFileImport;

/// <summary>
/// The bytes of one file of the pending import, streamed (range requests are supported).
/// </summary>
public sealed class GetGameFileImportFileEndpoint : ApiEndpoint
{
    private const string BinaryContentType = "application/octet-stream";

    public override void Map(WebApplication app) =>
        app.MapGet(GetGameFileImportFileRequest.Route, Handle);

    private static IResult Handle(string targetPath, GameFileImportStorage storage)
    {
        string? path = storage.FindFile(targetPath);

        return path is null ? TypedResults.NotFound() : TypedResults.PhysicalFile(path, BinaryContentType, enableRangeProcessing: true);
    }
}
