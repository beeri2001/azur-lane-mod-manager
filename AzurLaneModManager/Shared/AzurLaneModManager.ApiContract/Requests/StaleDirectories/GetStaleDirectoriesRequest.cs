namespace AzurLaneModManager.ApiContract.Requests.StaleDirectories;

/// <summary>
/// The stale directories in the Api's mod library: exactly the ones <see cref="DeleteStaleDirectoriesRequest"/> would delete.
/// </summary>
public sealed class GetStaleDirectoriesRequest : ApiRequest
{
    public const string Route = "/stale-directories";

    public override HttpMethod Method => HttpMethod.Get;

    public override string Path => Route;
}
