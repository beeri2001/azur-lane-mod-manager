namespace AzurLaneModManager.Tests.Support;

/// <summary>
/// Gives the same client for every name, so the test decides where the requests go: to a stand-in handler, a test host, or a server the test started.
/// The test owns the client and disposes it.
/// </summary>
public sealed class FakeHttpClientFactory : IHttpClientFactory
{
    private readonly HttpClient _client;

    public FakeHttpClientFactory(HttpClient client)
    {
        _client = client;
    }

    public HttpClient CreateClient(string name) =>
        _client;
}
