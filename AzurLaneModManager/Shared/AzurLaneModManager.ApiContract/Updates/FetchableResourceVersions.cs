namespace AzurLaneModManager.ApiContract.Updates;

/// <summary>
/// The Api's answer to a <see cref="Requests.FetchableResources.GetFetchableResourceVersionsRequest"/>, a
///  <see cref="Requests.FetchableResources.RefreshFetchableResourcesRequest"/> and a
///  <see cref="Requests.FetchableResources.RefreshOutdatedFetchableResourcesRequest"/>: the version of each fetchable resource it holds, and how its last fetch ended.
/// </summary>
public sealed class FetchableResourceVersions
{
    /// <summary>
    /// The version each resource holds, by its name (<see cref="FetchableResourceNames"/>); empty for one the Api has not fetched yet.
    /// </summary>
    public IReadOnlyDictionary<string, string> Versions { get; set; } = new Dictionary<string, string>();

    /// <summary>
    /// The last fetch of each resource, by its name; a resource the Api has not fetched since it started has none.
    /// </summary>
    public IReadOnlyDictionary<string, FetchableResourceFetch> LastFetches { get; set; } = new Dictionary<string, FetchableResourceFetch>();
}
