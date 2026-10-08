namespace AzurLaneModManager.ApiContract.Discovery;

/// <summary>
/// An Api found on the local network.
/// </summary>
public sealed class DiscoveredApi
{
    public string Name { get; }

    public Uri BaseUri { get; }

    public DiscoveredApi(string name, Uri baseUri)
    {
        Name = name;
        BaseUri = baseUri;
    }
}
