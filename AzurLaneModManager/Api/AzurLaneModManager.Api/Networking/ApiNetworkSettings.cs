using AzurLaneModManager.ApiContract.Discovery;

namespace AzurLaneModManager.Api.Networking;

/// <summary>
/// Where the Api listens.
/// The "Api" section of the configuration can set "Port" (default
/// <see cref="ApiDiscovery.DefaultPort"/>).
/// The Api always listens on every network interface, because the phone has to reach it, and advertises that port with mDNS.
/// </summary>
public sealed class ApiNetworkSettings
{
    private const string SectionName = "Api";
    private const string PortKey = "Port";

    public int Port { get; }

    private ApiNetworkSettings(int port)
    {
        Port = port;
    }

    /// <summary>
    /// Reads the settings from the configuration.
    /// </summary>
    public static class Factory
    {
        /// <exception cref="InvalidOperationException">The configured port is not a valid port number.</exception>
        public static ApiNetworkSettings FromConfiguration(IConfiguration configuration)
        {
            int port = configuration.GetSection(SectionName).GetValue(PortKey, ApiDiscovery.DefaultPort);

            if (port is < 1 or > 65535)
                throw new InvalidOperationException($"The configured port {port} (setting '{SectionName}:{PortKey}') is not a valid port number.");

            return new ApiNetworkSettings(port);
        }
    }
}
