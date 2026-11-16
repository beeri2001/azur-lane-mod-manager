using AzurLaneModManager.ApiContract.Updates;

namespace AzurLaneModManager.ApiContract.Requests.FetchableResources;

/// <summary>
/// Asks the Api to fetch every fetchable resource now, instead of at its next refresh.
/// It answers once the fetches have ended (after one that was running already), with a <see cref="FetchableResourceVersions"/> that tells how each ended.
/// </summary>
public sealed class RefreshFetchableResourcesRequest : ApiRequest
{
    public const string Route = "/fetchable-resources/refresh";

    public override HttpMethod Method => HttpMethod.Post;

    public override string Path => Route;
}
