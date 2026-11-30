using System.Net;
using System.Net.Sockets;
using System.Text;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiSearch.Identity;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.ApiSearch.Tests;

public sealed class ApiBuildCheckerTests : IDisposable
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(3);

    private readonly AppBuild _appBuild = new AppBuild();
    private readonly HttpClient _httpClient = new HttpClient();
    private readonly ApiBuildChecker _checker;

    public ApiBuildCheckerTests()
    {
        _checker = new ApiBuildChecker(_appBuild, new FakeHttpClientFactory(_httpClient));
    }

    public void Dispose() =>
        _httpClient.Dispose();

    [Fact]
    public async Task AnApiOfTheSameCommitIsTheSameBuild()
    {
        ApiBuildMatch match = await CompareWithAnswerAsync("200 OK", "application/json", $$"""{"buildCommit":"{{_appBuild.Commit}}"}""");

        Assert.Equal(ApiBuildMatch.SameBuild, match);
    }

    [Theory]
    [InlineData("200 OK", "application/json", """{"buildCommit":"0000000000000000000000000000000000000000"}""")]
    [InlineData("200 OK", "application/json", "null")]
    [InlineData("200 OK", "text/plain", "not json at all")]
    [InlineData("404 Not Found", "text/plain", "")]
    public async Task AnotherCommitAnAnswerThatIsNoVersionOrAnApiWithoutTheRouteIsAnotherBuild(string status, string contentType, string body)
    {
        ApiBuildMatch match = await CompareWithAnswerAsync(status, contentType, body);

        Assert.Equal(ApiBuildMatch.OtherBuild, match);
    }

    [Fact]
    public async Task NothingListeningIsNoAnswer()
    {
        using TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();

        ApiBuildMatch match = await _checker.CompareAsync(new Uri($"http://127.0.0.1:{port}/"), Timeout);

        Assert.Equal(ApiBuildMatch.NoAnswer, match);
    }

    private async Task<ApiBuildMatch> CompareWithAnswerAsync(string status, string contentType, string body)
    {
        using TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        Task answering = AnswerOnceAsync(listener, status, contentType, body);

        ApiBuildMatch match = await _checker.CompareAsync(new Uri($"http://127.0.0.1:{port}/"), Timeout);
        await answering;

        return match;
    }

    // Takes one connection, reads the request up to the empty line that ends it, and gives the answer.
    private static async Task AnswerOnceAsync(TcpListener listener, string status, string contentType, string body)
    {
        using TcpClient client = await listener.AcceptTcpClientAsync(TestContext.Current.CancellationToken);
        NetworkStream stream = client.GetStream();
        using StreamReader requestReader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
        while (!string.IsNullOrEmpty(await requestReader.ReadLineAsync(TestContext.Current.CancellationToken)))
        {
        }

        string response = $"HTTP/1.1 {status}\r\nContent-Type: {contentType}\r\nContent-Length: {Encoding.UTF8.GetByteCount(body)}\r\nConnection: close\r\n\r\n{body}";
        await stream.WriteAsync(Encoding.UTF8.GetBytes(response), TestContext.Current.CancellationToken);
    }
}
