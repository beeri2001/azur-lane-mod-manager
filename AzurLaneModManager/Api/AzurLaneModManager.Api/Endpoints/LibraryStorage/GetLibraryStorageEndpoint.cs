using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.ApiContract.LibraryStorage;
using AzurLaneModManager.ApiContract.Requests.LibraryStorage;

namespace AzurLaneModManager.Api.Endpoints.LibraryStorage;

/// <summary>
/// The size of the mod library and the space on its disk.
/// </summary>
public sealed class GetLibraryStorageEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapGet(GetLibraryStorageRequest.Route, Handle);

    private static IResult Handle(ModLibraryStorage modLibraryStorage)
    {
        LibraryStorageInfo storage = new LibraryStorageInfo
        {
            LibraryBytes = modLibraryStorage.MeasureLibraryBytes(),
            DiskSpace = modLibraryStorage.MeasureDiskSpace()
        };

        return TypedResults.Ok(storage);
    }
}
