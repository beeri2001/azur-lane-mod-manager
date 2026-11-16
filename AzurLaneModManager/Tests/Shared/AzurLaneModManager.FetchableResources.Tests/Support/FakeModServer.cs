using System.Net;
using System.Net.Sockets;
using System.Text;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiSearch.Discovery;

namespace AzurLaneModManager.FetchableResources.Tests.Support;

/// <summary>
/// A mod server on a free local port that answers the requests the test lets it answer, one at a time.
/// </summary>
internal sealed class FakeModServer : IDisposable
{
    private readonly TcpListener _listener = new TcpListener(IPAddress.Loopback, 0);

    public FakeModServer()
    {
        _listener.Start();
        int port = ((IPEndPoint)_listener.LocalEndpoint).Port;

        Api = new DiscoveredApi(AppIdentity.Name, new Uri($"http://127.0.0.1:{port}/"));
    }

    public DiscoveredApi Api { get; }

    /// <summary>
    /// Takes one connection, reads the request up to the empty line that ends it, and answers with <paramref name="body"/> as JSON.
    /// </summary>
    /// <returns>The request's first line.</returns>
    public async Task<string> AnswerOnceAsync(string body)
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        using TcpClient client = await _listener.AcceptTcpClientAsync(cancellationToken);
        NetworkStream stream = client.GetStream();
        using StreamReader requestReader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
        string requestLine = await requestReader.ReadLineAsync(cancellationToken) ?? string.Empty;
        while (!string.IsNullOrEmpty(await requestReader.ReadLineAsync(cancellationToken)))
        {
        }

        string response = $"HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: {Encoding.UTF8.GetByteCount(body)}\r\nConnection: close\r\n\r\n{body}";
        await stream.WriteAsync(Encoding.UTF8.GetBytes(response), cancellationToken);

        return requestLine;
    }

    /// <summary>
    /// An answer of the versions route with these versions, by resource name.
    /// </summary>
    public static string VersionsAnswer(params (string FileName, string Version)[] versions)
    {
        IEnumerable<string> query =
            from version in versions
            select $"\"{version.FileName}\":\"{version.Version}\"";

        return """{"versions":{""" + string.Join(",", query) + "}}";
    }

    public void Dispose() =>
        _listener.Stop();
}
