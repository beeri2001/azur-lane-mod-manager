using AzurLaneModManager.ApiContract.Updates;

namespace AzurLaneModManager.ApiContract.Requests.FetchableResources;

/// <summary>
/// Asks the Api to fetch the fetchable resources it did not fetch a moment ago, for an app that is about to use them.
/// It answers as a <see cref="RefreshFetchableResourcesRequest"/> does, and at once when there is nothing to fetch and no fetch runs already.
/// The Api finishes the fetch when the app no longer waits for the answer.
/// </summary>
public sealed class RefreshOutdatedFetchableResourcesRequest : ApiRequest
{
    public const string Route = "/fetchable-resources/refresh-outdated";

    public override HttpMethod Method => HttpMethod.Post;

    public override string Path => Route;
}
