using System.Net;
using System.Text;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Requests.Versions;

namespace AzurLaneModManager.Tests.Support;

/// <summary>
/// Stands in for the mod server's answers to what it is, which build it is and which release is the latest, without a network.
/// The test changes the answers between two questions, as a mod server that was updated or that heard of a new release does.
/// </summary>
public sealed class FakeVersionServer : HttpMessageHandler
{
    /// <summary>
    /// A commit that is never the tests' own.
    /// </summary>
    public const string OtherCommit = "0000000000000000000000000000000000000000";

    private int _latestVersionRequestCount;

    /// <summary>
    /// False: nothing listens, so every request fails to connect.
    /// </summary>
    public bool IsListening { get; set; } = true;

    public string Identity { get; set; } = AppIdentity.Name;

    /// <summary>
    /// The commit the server says it was built from; the tests' own at first.
    /// </summary>
    public string? BuildCommit { get; set; } = new AppBuild().Commit;

    /// <summary>
    /// The answer to the question for the latest release, as JSON.
    /// </summary>
    public string LatestVersionJson { get; set; } = """{"lookup":"NoRelease","apiBuild":"Unknown","askedBuild":"Unknown"}""";

    /// <summary>
    /// When set, a question for the latest release is answered only once this completes.
    /// </summary>
    public Task? LatestVersionHold { get; set; }

    public int LatestVersionRequestCount => Volatile.Read(ref _latestVersionRequestCount);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (!IsListening)
            throw new HttpRequestException(HttpRequestError.ConnectionError);

        switch (request.RequestUri?.AbsolutePath)
        {
            case GetIdentityRequest.Route:
                return CreateAnswer(Identity, "text/plain");
            case GetVersionRequest.Route:
                return CreateAnswer($$"""{"buildCommit":"{{BuildCommit}}"}""", "application/json");
            case GetLatestVersionRequest.Route:
                Interlocked.Increment(ref _latestVersionRequestCount);
                string answer = LatestVersionJson;
                if (LatestVersionHold is Task hold)
                    await hold.WaitAsync(cancellationToken);

                return CreateAnswer(answer, "application/json");
            default:
                return new HttpResponseMessage(HttpStatusCode.NotFound);
        }
    }

    private static HttpResponseMessage CreateAnswer(string body, string contentType) =>
        new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, contentType) };
}
