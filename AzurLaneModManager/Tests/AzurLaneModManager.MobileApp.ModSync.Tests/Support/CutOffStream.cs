namespace AzurLaneModManager.MobileApp.ModSync.Tests.Support;

/// <summary>
/// A download that breaks off: the stream gives the bytes it was made with, and then fails the way a dropped connection
/// does instead of ending.
/// </summary>
internal sealed class CutOffStream : Stream
{
    private readonly MemoryStream _content;

    public CutOffStream(byte[] content)
    {
        _content = new MemoryStream(content);
    }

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
        int readCount = await _content.ReadAsync(buffer, cancellationToken);
        if (readCount == 0)
            throw new IOException("The test cut the download off.");

        return readCount;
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
