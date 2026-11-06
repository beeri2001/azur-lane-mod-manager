namespace AzurLaneModManager.ApiContract.Requests.StaleDirectories;

/// <summary>
/// Delete the stale directories in the Api's mod library.
/// The request says nothing about what to delete: the Api decides, and deletes exactly what <see cref="GetStaleDirectoriesRequest"/> lists.
/// </summary>
public sealed class DeleteStaleDirectoriesRequest : ApiRequest
{
    public const string Route = GetStaleDirectoriesRequest.Route;

    public override HttpMethod Method => HttpMethod.Delete;

    public override string Path => Route;
}
