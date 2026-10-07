using AzurLaneModManager.Core.AzurLaneFiles;
using AzurLaneModManager.Core.AzurLaneFiles.Exceptions;
using AzurLaneModManager.MobileApp.ShizukuAccess.Commands;
using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;

namespace AzurLaneModManager.MobileApp.ShizukuAccess.Files;

/// <summary>
/// Changes Azur Lane files through Shizuku, using ordinary commands (sh, mv, mkdir, rm, rmdir) run with Shizuku's privileges.
/// Paths are checked by the path guard before anything is run, and the allowed directory itself is never changed.
/// </summary>
public sealed class AzurLaneFileWriter_Shizuku : IAzurLaneFileWriter
{
    private const string TemporaryFileSuffix = ".alm-part";

    private static readonly TimeSpan WriteTimeout = TimeSpan.FromMinutes(10);

    private readonly ShizukuFileCommandExecutor _executor;
    private readonly AzurLaneFilePathGuard _pathGuard;
    private readonly IAzurLaneFileReader _fileReader;
    private readonly ShizukuCommandRunner _commandRunner = new();
    private readonly Lock _pathsBeingWrittenLock = new();
    private readonly HashSet<string> _pathsBeingWritten = [];

    public AzurLaneFileWriter_Shizuku(ShizukuService shizukuService, AzurLaneFilePathGuard pathGuard, IAzurLaneFileReader fileReader)
    {
        _executor = new ShizukuFileCommandExecutor(shizukuService);
        _pathGuard = pathGuard;
        _fileReader = fileReader;
    }

    public async Task WriteAsync(string path, Stream content, CancellationToken cancellationToken = default)
    {
        string allowedPath = _pathGuard.ValidateForChange(path);
        string temporaryPath = allowedPath + TemporaryFileSuffix;

        // Only one write to a given path may run at a time; a second concurrent write to the same path would
        // otherwise race the first one for the same temporary file and for which one lands last.
        ClaimPathForWriting(allowedPath);

        try
        {
            // "mv" would move the temporary file into a directory instead of failing, so refuse that up front.
            if (await _fileReader.DirectoryExistsAsync(allowedPath, cancellationToken))
                throw new AzurLaneFileOperationFailedException("write", $"{allowedPath} is a directory");

            try
            {
                // The content goes to a temporary file first and is moved over the real file only when it is complete,
                // so a failed or cancelled write never leaves a half-written file at the real path. The path is passed
                // to the shell as an argument ($1), never as part of the command text.
                ShizukuCommandResult writeResult = await _executor.ExecuteAsync(WriteTemporaryFileAsync);
                if (writeResult.ExitCode != 0)
                    throw ShizukuCommandFailure.ToException(allowedPath, "write", writeResult);

                ShizukuCommandResult moveResult = await _executor.ExecuteAsync(MoveIntoPlaceAsync);
                if (moveResult.ExitCode != 0)
                    throw ShizukuCommandFailure.ToException(allowedPath, "write", moveResult);
            }
            catch
            {
                await RemoveTemporaryFileQuietlyAsync(temporaryPath);
                throw;
            }
        }
        finally
        {
            ReleasePathAfterWriting(allowedPath);
        }

        Task<ShizukuCommandResult> WriteTemporaryFileAsync() =>
            _commandRunner.RunWithInputAsync(["sh", "-c", "cat > \"$1\"", "sh", temporaryPath], content, cancellationToken, WriteTimeout);

        Task<ShizukuCommandResult> MoveIntoPlaceAsync() =>
            _commandRunner.RunAsync(["mv", "-f", temporaryPath, allowedPath], cancellationToken);
    }

    public async Task DeleteAsync(string path, bool recursive = false, CancellationToken cancellationToken = default)
    {
        string allowedPath = _pathGuard.ValidateForChange(path);

        // Deleting is idempotent: the desired end state is "this path does not exist", so if it is already gone
        // (never existed, already deleted, or removed by something else concurrently) that counts as success,
        // not a failure. A non-empty directory with recursive false is still refused; that is a real conflict,
        // not an already-achieved end state.
        if (!await _fileReader.ExistsAsync(allowedPath, cancellationToken))
            return;

        string[] arguments;
        if (await _fileReader.DirectoryExistsAsync(allowedPath, cancellationToken))
            arguments = recursive ? ["rm", "-r", allowedPath] : ["rmdir", allowedPath];
        else
            arguments = ["rm", allowedPath];

        try
        {
            ShizukuCommandResult result = await _executor.ExecuteAsync(DeleteCommandAsync);
            if (result.ExitCode != 0)
                throw ShizukuCommandFailure.ToException(allowedPath, "delete", result);
        }
        catch (AzurLaneFileNotFoundException)
        {
            // Something else deleted it between the check above and this command; the end state we wanted
            // (the path is gone) is already true.
        }

        Task<ShizukuCommandResult> DeleteCommandAsync() =>
            _commandRunner.RunAsync(arguments, cancellationToken);
    }

    public async Task CreateDirectoryAsync(string path, CancellationToken cancellationToken = default)
    {
        string allowedPath = _pathGuard.ValidateForChange(path);

        // Idempotent for the same reason as DeleteAsync: "mkdir -p" succeeds when the directory already exists
        // (unlike a plain "mkdir", which differs between devices), so the desired end state is reached either way.
        ShizukuCommandResult result = await _executor.ExecuteAsync(CreateDirectoryCommandAsync);
        if (result.ExitCode != 0)
            throw ShizukuCommandFailure.ToException(allowedPath, "create directory", result);

        Task<ShizukuCommandResult> CreateDirectoryCommandAsync() =>
            _commandRunner.RunAsync(["mkdir", "-p", allowedPath], cancellationToken);
    }

    private async Task RemoveTemporaryFileQuietlyAsync(string temporaryPath)
    {
        try
        {
            await _executor.ExecuteAsync(RemoveTemporaryFileAsync);
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[{nameof(AzurLaneFileWriter_Shizuku)}] Removing {temporaryPath} failed: {exception.Message}");
        }

        Task<ShizukuCommandResult> RemoveTemporaryFileAsync() =>
            _commandRunner.RunAsync(["rm", "-f", temporaryPath], CancellationToken.None);
    }

    private void ClaimPathForWriting(string path)
    {
        lock (_pathsBeingWrittenLock)
        {
            if (!_pathsBeingWritten.Add(path))
                throw new AzurLaneFileWriteInProgressException(path);
        }
    }

    private void ReleasePathAfterWriting(string path)
    {
        lock (_pathsBeingWrittenLock)
        {
            _pathsBeingWritten.Remove(path);
        }
    }
}
