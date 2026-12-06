using AzurLaneModManager.ApiContract.Requests;

namespace AzurLaneModManager.DesktopApp.ModUpload.Tests;

/// <summary>
/// Sits between the app's clients and the in-process Api and records every request, so a test can tell what was sent.
/// </summary>
internal sealed class RequestRecordingHandler : DelegatingHandler
{
    private readonly Lock _lock = new Lock();
    private readonly List<(HttpMethod Method, string Path)> _requests = [];

    /// <summary>
    /// Runs before a request is passed on, or null.
    /// </summary>
    public Func<HttpRequestMessage, Task>? BeforeSendAsync { get; init; }

    /// <summary>
    /// How many requests so far had the method and the path of <paramref name="request"/>.
    /// </summary>
    public int CountOf(ApiRequest request)
    {
        lock (_lock)
            return _requests.Count(sent => sent.Method == request.Method && sent.Path == request.Path);
    }

    public void Clear()
    {
        lock (_lock)
            _requests.Clear();
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        lock (_lock)
            _requests.Add((request.Method, request.RequestUri!.AbsolutePath));

        if (BeforeSendAsync is not null)
            await BeforeSendAsync(request);

        return await base.SendAsync(request, cancellationToken);
    }
}
