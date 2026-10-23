using System.Collections.Concurrent;
using System.Net;
using System.Text;

namespace AzurLaneModManager.Api.FetchableResources.Tests;

/// <summary>
/// Stands in for GitHub: answers a request for a file with what it was told to serve for it (404 otherwise), and records
/// the addresses asked for.
/// </summary>
public sealed class FakeResourceServer : HttpMessageHandler
{
    private readonly ConcurrentDictionary<Uri, HttpStatusCode> _statusCodes = [];
    private readonly ConcurrentDictionary<Uri, string> _bodies = [];
    private bool _isUnreachable;

    public ConcurrentQueue<Uri> RequestedAddresses { get; } = [];

    public void Serve(Uri address, string body)
    {
        _statusCodes[address] = HttpStatusCode.OK;
        _bodies[address] = body;
    }

    public void Fail(Uri address, HttpStatusCode statusCode) =>
        _statusCodes[address] = statusCode;

    public void BeUnreachable() =>
        _isUnreachable = true;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Uri address = request.RequestUri!;
        RequestedAddresses.Enqueue(address);
        if (_isUnreachable)
            throw new HttpRequestException("The test's server cannot be reached.");

        HttpStatusCode statusCode = _statusCodes.GetValueOrDefault(address, HttpStatusCode.NotFound);
        string body = _bodies.GetValueOrDefault(address, string.Empty);
        HttpResponseMessage response = new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(body, Encoding.UTF8)
        };

        return Task.FromResult(response);
    }
}
