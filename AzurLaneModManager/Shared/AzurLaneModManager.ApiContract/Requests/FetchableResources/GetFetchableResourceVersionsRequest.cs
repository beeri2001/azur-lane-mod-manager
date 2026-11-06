using AzurLaneModManager.ApiContract.Updates;

namespace AzurLaneModManager.ApiContract.Requests.FetchableResources;

/// <summary>
/// Asks the Api which version of each fetchable resource it holds.
/// It answers with a <see cref="FetchableResourceVersions"/>, so an app can tell when to read a resource's data again without reading it.
/// </summary>
public sealed class GetFetchableResourceVersionsRequest : ApiRequest
{
    public const string Route = "/fetchable-resources/versions";

    public override HttpMethod Method => HttpMethod.Get;

    public override string Path => Route;
}
