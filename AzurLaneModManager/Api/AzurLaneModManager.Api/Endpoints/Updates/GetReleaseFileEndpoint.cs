using AzurLaneModManager.Api.Updates;
using AzurLaneModManager.ApiContract.Requests.Versions;
using AzurLaneModManager.ApiContract.Updates;
using Microsoft.Net.Http.Headers;

namespace AzurLaneModManager.Api.Endpoints.Updates;

/// <summary>
/// A file of the latest release, by its kind, for an app to update itself (see <see cref="GetReleaseFileRequest"/>).
/// Its ETag is its digest, so a resumed request whose If-Range names another release's file gets the whole file instead of a part.
/// </summary>
public sealed class GetReleaseFileEndpoint : ApiEndpoint
{
    private const string BinaryContentType = "application/octet-stream";

    public override void Map(WebApplication app) =>
        app.MapGet(GetReleaseFileRequest.Route, HandleAsync);

    // The release is looked up first, so the file is one of the latest release the Api knows; a file of a release that changed meanwhile is told apart by its ETag.
    private static async Task<IResult> HandleAsync(string kind, LatestVersionService latestVersionService, ReleaseFileService releaseFileService, CancellationToken cancellationToken)
    {
        await latestVersionService.GetAsync(null, cancellationToken);
        ReadyReleaseFile? ready = releaseFileService.FindReadyFile(kind);
        if (ready is not null)
            return TypedResults.PhysicalFile(ready.Path, BinaryContentType, ready.File.Name, entityTag: new EntityTagHeaderValue($"\"{ready.File.Sha256}\""), enableRangeProcessing: true);

        releaseFileService.StartDownload(kind);
        if (!releaseFileService.GetStatuses().TryGetValue(kind, out ReleaseFileStatus? status))
            return TypedResults.NotFound();

        return TypedResults.Json(status, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
}
