namespace AzurLaneModManager.ApiContract.Requests.LibraryStorage;

/// <summary>
/// The size of the Api's mod library and the space on its disk.
/// Working out the size reads every file's length, so it is not for asking often; <see cref="GetDiskSpaceRequest"/> is.
/// </summary>
public sealed class GetLibraryStorageRequest : ApiRequest
{
    public const string Route = "/library-storage";

    public override HttpMethod Method => HttpMethod.Get;

    public override string Path => Route;
}
