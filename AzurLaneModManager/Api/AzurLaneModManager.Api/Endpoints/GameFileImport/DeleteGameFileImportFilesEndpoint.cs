using AzurLaneModManager.Api.GameFileImport;
using AzurLaneModManager.ApiContract.GameFileImport;
using AzurLaneModManager.ApiContract.Requests.GameFileImport;

namespace AzurLaneModManager.Api.Endpoints.GameFileImport;

/// <summary>
/// Deletes the files of the pending import the desktop app names, as they were when it listed them: a file the phone sent again since stays.
/// 409 when a file could not be deleted (in use); sending the request again deletes what is left.
/// </summary>
public sealed class DeleteGameFileImportFilesEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapPost(DeleteGameFileImportFilesRequest.Route, Handle);

    private static IResult Handle(List<GameFileImportFile> files, GameFileImportStorage storage, ILogger<DeleteGameFileImportFilesEndpoint> logger)
    {
        try
        {
            storage.Delete(files);

            return TypedResults.NoContent();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(exception, "A file of the pending import could not be deleted.");

            return TypedResults.Conflict();
        }
    }
}
