using Moe.Shizuku.Server;

namespace AzurLaneModManager.MobileApp.ShizukuAccess.Commands;

/// <summary>
/// A read-only stream over the output of a command run through Shizuku. When the output ends, the exit code
/// is checked, so a command that failed (for example a missing file) throws instead of looking like an empty file.
/// </summary>
internal sealed class ShizukuProcessStream : Stream
{
    private readonly IRemoteProcess _process;
    private readonly string _filePath;
    private readonly FileStream _standardOutput;
    private readonly FileStream _standardError;
    private readonly Func<Exception, Exception> _translateException;
    private bool _exitCodeChecked;
    private bool _disposed;

    public ShizukuProcessStream(IRemoteProcess process, string filePath, FileStream standardOutput, FileStream standardError, Func<Exception, Exception> translateException)
    {
        _process = process;
        _filePath = filePath;
        _standardOutput = standardOutput;
        _standardError = standardError;
        _translateException = translateException;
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

    public override void Flush()
    {
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        return Read(buffer.AsSpan(offset, count));
    }

    public override int Read(Span<byte> buffer)
    {
        int readCount;
        try
        {
            readCount = _standardOutput.Read(buffer);
        }
        catch (Exception exception)
        {
            throw _translateException(exception);
        }

        if (readCount == 0)
            ThrowIfCommandFailed();

        return readCount;
    }

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
    {
        return ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();
    }

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        int readCount;
        try
        {
            readCount = await _standardOutput.ReadAsync(buffer, cancellationToken);
        }
        catch (Exception exception)
        {
            throw _translateException(exception);
        }

        if (readCount == 0)
            await ThrowIfCommandFailedAsync();

        return readCount;
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing && !_disposed)
        {
            _disposed = true;
            ShizukuCommandRunner.DestroyQuietly(_process);
            _standardOutput.Dispose();
            _standardError.Dispose();
            _process.Dispose();
        }

        base.Dispose(disposing);
    }

    private void ThrowIfCommandFailed()
    {
        if (_exitCodeChecked)
            return;

        _exitCodeChecked = true;

        int exitCode;
        try
        {
            exitCode = _process.WaitFor();
        }
        catch (Exception exception)
        {
            throw _translateException(exception);
        }

        if (exitCode != 0)
            throw ShizukuCommandFailure.ToException(_filePath, "read", new ShizukuCommandResult(exitCode, string.Empty, ReadStandardError()));
    }

    private async Task ThrowIfCommandFailedAsync()
    {
        if (_exitCodeChecked)
            return;

        _exitCodeChecked = true;

        int exitCode;
        try
        {
            exitCode = await Task.Run(_process.WaitFor);
        }
        catch (Exception exception)
        {
            throw _translateException(exception);
        }

        if (exitCode != 0)
            throw ShizukuCommandFailure.ToException(_filePath, "read", new ShizukuCommandResult(exitCode, string.Empty, ReadStandardError()));
    }

    private string ReadStandardError()
    {
        using StreamReader reader = new(_standardError, leaveOpen: true);
        return reader.ReadToEnd();
    }
}
