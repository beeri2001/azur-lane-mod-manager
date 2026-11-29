using System.Net;

namespace AzurLaneModManager.Api.Tests.Updates;

// Serves set files at set paths, as GitHub's download host does; any other path is not found.
// Answers can be held back until a test lets them go, and a file can stall after its headers, sending nothing more.
internal sealed class FakeDownloads : HttpMessageHandler
{
    private readonly Lock _lock = new Lock();
    private readonly Dictionary<string, byte[]> _files = [];
    private readonly HashSet<string> _stallingPaths = [];
    private readonly List<string> _requestedPaths = [];
    private TaskCompletionSource _answersHeld = CreateReleasedGate();

    public void Serve(string path, byte[] content)
    {
        lock (_lock)
        {
            _files[path] = content;
            _stallingPaths.Remove(path);
        }
    }

    public void Stall(string path)
    {
        lock (_lock)
            _stallingPaths.Add(path);
    }

    public void HoldAnswers()
    {
        lock (_lock)
            _answersHeld = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    public void ReleaseAnswers()
    {
        lock (_lock)
            _answersHeld.TrySetResult();
    }

    public int RequestCount(string path)
    {
        lock (_lock)
            return _requestedPaths.Count(requested => requested == path);
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        string path = Uri.UnescapeDataString(request.RequestUri!.AbsolutePath.TrimStart('/'));
        Task answersHeld;
        byte[]? content;
        bool stalls;
        lock (_lock)
        {
            _requestedPaths.Add(path);
            answersHeld = _answersHeld.Task;
            content = _files.GetValueOrDefault(path);
            stalls = _stallingPaths.Contains(path);
        }

        await answersHeld.WaitAsync(cancellationToken);
        if (stalls)
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(new StallingStream()), RequestMessage = request };
        if (content is null)
            return new HttpResponseMessage(HttpStatusCode.NotFound) { RequestMessage = request };

        return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(content), RequestMessage = request };
    }

    private static TaskCompletionSource CreateReleasedGate()
    {
        TaskCompletionSource gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        gate.SetResult();
        return gate;
    }

    // A body that never sends a byte, until the reader gives up.
    private sealed class StallingStream : Stream
    {
        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return 0;
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

        public override int Read(byte[] buffer, int offset, int count) =>
            throw new NotSupportedException();

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin) =>
            throw new NotSupportedException();

        public override void SetLength(long value) =>
            throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) =>
            throw new NotSupportedException();
    }
}
