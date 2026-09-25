namespace AzurLaneModManager.Core.Discovery;

/// <summary>
/// What the Api and the apps agree on so an app can find the Api on the local network without any setup: the Api
/// advertises itself with mDNS/DNS-SD as a service of this type, and the apps browse for it.
/// </summary>
public static class ApiDiscovery
{
    /// <summary>
    /// The mDNS/DNS-SD service type, without the ".local" ending.
    /// </summary>
    public const string ServiceType = "_azurlanemodmanager._tcp";

    /// <summary>
    /// The port the Api listens on unless its configuration says otherwise. The apps read the actual port from the
    /// advertisement; this is what a manually typed address falls back to.
    /// </summary>
    public const int DefaultPort = 5050;

    /// <summary>
    /// The path that answers with <see cref="AppIdentity.Name"/>, so an app can check that an address really is the Api.
    /// </summary>
    public const string IdentityPath = "/";
}
