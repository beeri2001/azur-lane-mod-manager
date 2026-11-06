namespace AzurLaneModManager.ApiContract.Updates;

/// <summary>
/// The Api's answer to a <see cref="Requests.FetchableResources.GetFetchableResourceVersionsRequest"/>: the version of each fetchable resource it holds.
/// </summary>
public sealed class FetchableResourceVersions
{
    /// <summary>
    /// The version each resource holds, by its name (<see cref="FetchableResourceNames"/>); empty for one the Api has not fetched yet.
    /// </summary>
    public IReadOnlyDictionary<string, string> Versions { get; set; } = new Dictionary<string, string>();
}
