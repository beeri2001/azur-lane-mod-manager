using AzurLaneModManager.Api.GameFileImport;
using AzurLaneModManager.ApiContract.Requests.GameFileImport;

namespace AzurLaneModManager.Api.Endpoints.GameFileImport;

/// <summary>
/// Lists the files of the pending import.
/// </summary>
public sealed class GetGameFileImportEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapGet(GetGameFileImportRequest.Route, Handle);

    private static IResult Handle(GameFileImportStorage storage) =>
        TypedResults.Ok(storage.List());
}
