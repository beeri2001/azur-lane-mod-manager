using System.Net;
using System.Net.Sockets;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Tests.Support;

/// <summary>
/// Ports on this PC for the tests' servers: never the Api's default port, where the user's own Api may run.
/// </summary>
public sealed class LocalPorts
{
    /// <summary>
    /// A port where nothing listens right now.
    /// </summary>
    public int FindFree()
    {
        TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();

        return port;
    }

    /// <summary>
    /// The base address of a server on <paramref name="port"/> of this PC.
    /// </summary>
    public Uri UriOf(int port) =>
        new UriBuilder(Uri.UriSchemeHttp, IPAddress.Loopback.ToString(), port).Uri;
}
