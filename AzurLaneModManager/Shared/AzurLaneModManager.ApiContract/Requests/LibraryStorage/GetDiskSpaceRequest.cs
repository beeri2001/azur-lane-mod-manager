namespace AzurLaneModManager.ApiContract.Requests.LibraryStorage;

/// <summary>
/// The space on the disk that holds the Api's mod library, without the library's size: quick enough to ask every few seconds.
/// </summary>
public sealed class GetDiskSpaceRequest : ApiRequest
{
    public const string Route = "/disk-space";

    public override HttpMethod Method => HttpMethod.Get;

    public override string Path => Route;
}
