using System.Security.Cryptography;

namespace AzurLaneModManager.MobileApp.GameFileImport;

/// <summary>
/// Reads another stream and hashes (SHA-256) and counts what passes through, so a file can be sent and hashed in one read.
/// The hash is kept once the stream is read to its end, so it can still be asked for after whoever read it disposed it (as the HttpClient does with a request's body).
/// Disposing it leaves the stream it reads open.
/// </summary>
internal sealed class HashingReadStream : Stream
{
    private readonly Stream _source;
    private readonly IncrementalHash _hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    private long _readLength;
    private string? _completeHash;

    public HashingReadStream(Stream source)
    {
        _source = source;
    }

    /// <summary>
    /// How many bytes were read so far.
    /// </summary>
    public long ReadLength => _readLength;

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
    /// The SHA-256 of everything that was read, lowercase hex; null until the stream was read to its end.
    /// </summary>
    public string? CompleteHash => _completeHash;

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        int readCount = await _source.ReadAsync(buffer, cancellationToken);
        Add(buffer.Span[..readCount]);

        return readCount;
    }

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    public override int Read(byte[] buffer, int offset, int count)
    {
        int readCount = _source.Read(buffer, offset, count);
        Add(buffer.AsSpan(offset, readCount));

        return readCount;
    }

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin) =>
        throw new NotSupportedException();

    public override void SetLength(long value) =>
        throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) =>
        throw new NotSupportedException();

    // A read of nothing is the end of the stream.
    private void Add(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length == 0)
        {
            _completeHash ??= Convert.ToHexStringLower(_hash.GetCurrentHash());
            return;
        }

        _hash.AppendData(bytes);
        _readLength += bytes.Length;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _hash.Dispose();

        base.Dispose(disposing);
    }
}
