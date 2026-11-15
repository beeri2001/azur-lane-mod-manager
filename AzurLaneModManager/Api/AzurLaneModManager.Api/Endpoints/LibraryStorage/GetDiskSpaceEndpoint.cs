using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.ApiContract.Requests.LibraryStorage;

namespace AzurLaneModManager.Api.Endpoints.LibraryStorage;

/// <summary>
/// The space on the mod library's disk, without the library's size, so it is quick.
/// </summary>
public sealed class GetDiskSpaceEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapGet(GetDiskSpaceRequest.Route, Handle);

    private static IResult Handle(ModLibraryStorage modLibraryStorage) =>
        TypedResults.Ok(modLibraryStorage.MeasureDiskSpace());
}
