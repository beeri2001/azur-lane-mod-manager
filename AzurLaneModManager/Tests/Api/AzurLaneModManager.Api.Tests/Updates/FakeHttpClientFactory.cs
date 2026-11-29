namespace AzurLaneModManager.Api.Tests.Updates;

// Gives clients that send through one handler, whatever their name, and leave it open for the next client.
internal sealed class FakeHttpClientFactory : IHttpClientFactory
{
    private readonly HttpMessageHandler _handler;

    public FakeHttpClientFactory(HttpMessageHandler handler)
    {
        _handler = handler;
    }

    public HttpClient CreateClient(string name) =>
        new HttpClient(_handler, disposeHandler: false);
}
