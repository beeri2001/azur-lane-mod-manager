using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Requests;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.MobileApp.ModSync.Tests.Support;

/// <summary>
/// Sits between the sync and the in-process Api, records every request, and breaks the requests the test names: per request path it can answer a status of its own,
///  fail as if the Api were unreachable, change a file's bytes, cut a download off halfway, or hold one request until the test releases it.
/// It can also change the mod list the Api answers.
/// The faults stay until <see cref="ClearFaults"/>; a hold applies to the next request only.
/// </summary>
internal sealed class FaultInjectingHandler : DelegatingHandler
{
    private static readonly JsonSerializerOptions JsonOptions = ApiJson.CreateOptions();
    private static readonly string ModListPath = new GetModsRequest().Path;

    private readonly Lock _lock = new();
    private readonly List<string> _requestedPaths = [];
    private readonly Dictionary<string, HttpStatusCode> _statusesByPath = [];
    private readonly Dictionary<string, ConnectionFailurePlatform> _connectionFailuresByPath = [];
    private readonly HashSet<string> _corruptedPaths = [];
    private readonly HashSet<string> _cutOffPaths = [];
    private readonly Dictionary<string, RequestHold> _holdsByPath = [];
    private Action<List<Mod>>? _modListChange;

    /// <summary>
    /// The paths of every request so far, in order.
    /// </summary>
    public IReadOnlyList<string> RequestedPaths
    {
        get
        {
            lock (_lock)
                return _requestedPaths.ToList();
        }
    }

    /// <summary>
    /// Answer <paramref name="status"/> to the request, without asking the Api.
    /// </summary>
    public void AnswerStatus(ApiRequest request, HttpStatusCode status)
    {
        lock (_lock)
            _statusesByPath[request.Path] = status;
    }

    /// <summary>
    /// Fail the request the way an Api that cannot be reached does, as <paramref name="platform"/> reports it.
    /// </summary>
    public void MakeUnreachable(ApiRequest request, ConnectionFailurePlatform platform)
    {
        lock (_lock)
            _connectionFailuresByPath[request.Path] = platform;
    }

    /// <summary>
    /// Pass on the Api's answer with its first byte changed: the same size, but a different hash.
    /// </summary>
    public void CorruptContent(ApiRequest request)
    {
        lock (_lock)
            _corruptedPaths.Add(request.Path);
    }

    /// <summary>
    /// Pass on the first half of the Api's answer, and then fail the way a dropped connection does.
    /// </summary>
    public void CutOffContent(ApiRequest request)
    {
        lock (_lock)
            _cutOffPaths.Add(request.Path);
    }

    /// <summary>
    /// Hold the next request for this path before it reaches the Api, until the test releases it.
    /// </summary>
    public RequestHold HoldNext(ApiRequest request)
    {
        RequestHold hold = new RequestHold();

        lock (_lock)
            _holdsByPath[request.Path] = hold;

        return hold;
    }

    /// <summary>
    /// Change the mod list the Api answers before the sync reads it.
    /// </summary>
    public void ChangeModList(Action<List<Mod>> change)
    {
        lock (_lock)
            _modListChange = change;
    }

    /// <summary>
    /// Let every request through to the Api unchanged again.
    /// </summary>
    public void ClearFaults()
    {
        lock (_lock)
        {
            _statusesByPath.Clear();
            _connectionFailuresByPath.Clear();
            _corruptedPaths.Clear();
            _cutOffPaths.Clear();
            _holdsByPath.Clear();
            _modListChange = null;
        }
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        string path = request.RequestUri!.AbsolutePath;
        RequestHold? hold;
        HttpStatusCode? status;
        ConnectionFailurePlatform? connectionFailure;
        bool isCorrupted;
        bool isCutOff;
        Action<List<Mod>>? modListChange;

        lock (_lock)
        {
            _requestedPaths.Add(path);
            if (_holdsByPath.Remove(path, out hold))
                hold.MarkReached();

            status = _statusesByPath.TryGetValue(path, out HttpStatusCode faultStatus) ? faultStatus : null;
            connectionFailure = _connectionFailuresByPath.TryGetValue(path, out ConnectionFailurePlatform platform) ? platform : null;
            isCorrupted = _corruptedPaths.Contains(path);
            isCutOff = _cutOffPaths.Contains(path);
            modListChange = path == ModListPath ? _modListChange : null;
        }

        if (hold is not null)
            await hold.WaitForReleaseAsync(cancellationToken);

        if (connectionFailure is ConnectionFailurePlatform failurePlatform)
            throw CreateConnectionFailure(failurePlatform);

        if (status is HttpStatusCode answer)
            return new HttpResponseMessage(answer) { RequestMessage = request };

        HttpResponseMessage response = await base.SendAsync(request, cancellationToken);

        if (isCorrupted)
            await ReplaceContentAsync(response, CorruptBytes);

        if (isCutOff)
            await ReplaceContentAsync(response, CutOff);

        if (modListChange is not null)
            await ChangeModListAsync(response, modListChange, cancellationToken);

        return response;

        static HttpContent CorruptBytes(byte[] content)
        {
            content[0] ^= 0xFF;

            return new ByteArrayContent(content);
        }

        static HttpContent CutOff(byte[] content) =>
            new StreamContent(new CutOffStream(content[..(content.Length / 2)]));
    }

    // Android wraps Java's ConnectException; a plain IOException stands in for it here.
    private static Exception CreateConnectionFailure(ConnectionFailurePlatform platform) =>
        platform == ConnectionFailurePlatform.Android
            ? new WebException("Failed to connect (made by the test).", new IOException("Connection refused (made by the test)."))
            : new HttpRequestException("The test made the Api unreachable.");

    // The new content keeps the old one's content type: the sync names a preview by it.
    private static async Task ReplaceContentAsync(HttpResponseMessage response, Func<byte[], HttpContent> createContent)
    {
        byte[] content = await response.Content.ReadAsByteArrayAsync();
        HttpContent newContent = createContent(content);
        newContent.Headers.ContentType = response.Content.Headers.ContentType;

        response.Content.Dispose();
        response.Content = newContent;
    }

    private static async Task ChangeModListAsync(HttpResponseMessage response, Action<List<Mod>> change, CancellationToken cancellationToken)
    {
        List<Mod> mods = await response.Content.ReadFromJsonAsync<List<Mod>>(JsonOptions, cancellationToken) ?? [];
        change(mods);

        response.Content.Dispose();
        response.Content = JsonContent.Create(mods, options: JsonOptions);
    }

    /// <summary>
    /// One request held before it reaches the Api.
    /// </summary>
    public sealed class RequestHold
    {
        private readonly TaskCompletionSource _reached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _released = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>
        /// Completes when the request arrived and is being held.
        /// </summary>
        public Task Reached => _reached.Task;

        public void Release() =>
            _released.TrySetResult();

        public void MarkReached() =>
            _reached.TrySetResult();

        public Task WaitForReleaseAsync(CancellationToken cancellationToken) =>
            _released.Task.WaitAsync(cancellationToken);
    }
}
