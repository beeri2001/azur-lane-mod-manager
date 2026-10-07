namespace AzurLaneModManager.Api.Tests.Support;

/// <summary>
/// A stream that stops at its first read until the test lets it go on: while it waits, the file it carries is "still
/// being received", without depending on timing. <see cref="ReadingStarted"/> completes when the reader got there.
/// </summary>
internal sealed class GatedStream : Stream
{
    private readonly MemoryStream _content;
    private readonly TaskCompletionSource _readingStarted =
        new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _goOn = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

    public GatedStream(byte[] content)
    {
        _content = new MemoryStream(content);
    }

    public Task ReadingStarted => _readingStarted.Task;

    public override bool CanRead => true;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    /// <summary>
    /// Let the reader go on.
    /// </summary>
    public void GoOn() =>
        _goOn.TrySetResult();

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        if (_readingStarted.TrySetResult())
            await _goOn.Task.WaitAsync(cancellationToken);

        return await _content.ReadAsync(buffer, cancellationToken);
    }

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    // Everything that reads this stream reads it asynchronously.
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

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _content.Dispose();

        base.Dispose(disposing);
    }
}
