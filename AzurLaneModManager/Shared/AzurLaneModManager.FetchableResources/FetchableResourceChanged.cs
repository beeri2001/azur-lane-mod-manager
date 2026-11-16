using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.Events;

namespace AzurLaneModManager.FetchableResources;

/// <summary>
/// The mod server holds another version of a fetchable resource than the app saw last, or the app saw none of it yet: the feature that shows its data reads it
///  again.
/// </summary>
public sealed class FetchableResourceChanged : AppEvent
{
    /// <summary>
    /// The mod server that holds the resource.
    /// </summary>
    public DiscoveredApi Api { get; }

    /// <summary>
    /// The resource's file name, one of the ApiContract's <see cref="ApiContract.Updates.FetchableResourceNames"/>.
    /// </summary>
    public string FileName { get; }

    public string Version { get; }

    public FetchableResourceChanged(DiscoveredApi api, string fileName, string version)
    {
        Api = api;
        FileName = fileName;
        Version = version;
    }
}
