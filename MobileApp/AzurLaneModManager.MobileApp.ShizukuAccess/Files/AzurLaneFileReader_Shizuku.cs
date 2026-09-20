using AzurLaneModManager.Core.AzurLaneFiles;
using AzurLaneModManager.Core.AzurLaneFiles.Exceptions;
using AzurLaneModManager.MobileApp.ShizukuAccess.Commands;
using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;

namespace AzurLaneModManager.MobileApp.ShizukuAccess.Files;

/// <summary>
/// Reads Azur Lane files through Shizuku, using ordinary commands (find, test, cat) run with Shizuku's privileges.
/// Paths are checked by the path guard before anything is run.
/// </summary>
public sealed class AzurLaneFileReader_Shizuku : IAzurLaneFileReader
{
    private readonly ShizukuService _shizukuService;
    private readonly AzurLaneFilePathGuard _pathGuard;
    private readonly ShizukuCommandRunner _commandRunner = new();

    public AzurLaneFileReader_Shizuku(ShizukuService shizukuService, AzurLaneFilePathGuard pathGuard)
    {
        _shizukuService = shizukuService;
        _pathGuard = pathGuard;
    }

    public Task<bool> ExistsAsync(string path, CancellationToken cancellationToken = default)
    {
        return TestAsync("-e", path, cancellationToken);
    }

    public Task<bool> DirectoryExistsAsync(string path, CancellationToken cancellationToken = default)
    {
        return TestAsync("-d", path, cancellationToken);
    }

    public async Task<IReadOnlyList<AzurLaneFileEntry>> ListAsync(string directoryPath, CancellationToken cancellationToken = default)
    {
        string allowedPath = _pathGuard.Validate(directoryPath);

        // One call lists the whole directory. Each kind of entry prints its own label ("d" or "f", which
        // ShizukuListingParser reads back), then its size and name.
        string[] arguments =
        [
            "find", allowedPath, "-maxdepth", "1", "-mindepth", "1",
            "(", "-type", "d", "-printf", @"d|%s|%f\n", ")",
            "-o",
            "(", "-type", "f", "-printf", @"f|%s|%f\n", ")"
        ];

        ShizukuCommandResult result = await ExecuteAsync(() => _commandRunner.RunAsync(arguments, cancellationToken));
        if (result.ExitCode != 0)
            throw ShizukuCommandFailure.ToException(allowedPath, "list", result);

        return ShizukuListingParser.Parse(allowedPath, result.StandardOutput);
    }

    public Task<Stream> OpenReadAsync(string path, CancellationToken cancellationToken = default)
    {
        string allowedPath = _pathGuard.Validate(path);
        return ExecuteAsync(() => Task.FromResult(_commandRunner.StartStreaming(["cat", allowedPath], allowedPath)));
    }

    private async Task<bool> TestAsync(string option, string path, CancellationToken cancellationToken)
    {
        string allowedPath = _pathGuard.Validate(path);

        ShizukuCommandResult result = await ExecuteAsync(() => _commandRunner.RunAsync(["test", option, allowedPath], cancellationToken));
        if (result.ExitCode == 0)
            return true;

        // "test" exits with 1 when the answer is no, and with anything else when it could not check.
        if (result.ExitCode == 1)
            return false;

        throw ShizukuCommandFailure.ToException(allowedPath, "exists", result);
    }

    private async Task<T> ExecuteAsync<T>(Func<Task<T>> operation)
    {
        if (_shizukuService.State != ShizukuState.Ready)
            throw new AzurLaneFileAccessUnavailableException($"Shizuku is not ready (state: {_shizukuService.State})");

        try
        {
            return await operation();
        }
        catch (Android.OS.RemoteException exception)
        {
            throw ConnectionLost(exception);
        }
        catch (Java.Lang.SecurityException exception)
        {
            throw ConnectionLost(exception);
        }
        catch (Java.Lang.IllegalStateException exception)
        {
            throw ConnectionLost(exception);
        }
        catch (IOException exception)
        {
            throw new AzurLaneFileOperationFailedException("command", exception.Message, innerException: exception);
        }
    }

    // The connection or the permission went away underneath us: refresh the state so the app shows what happened.
    private AzurLaneFileAccessUnavailableException ConnectionLost(Exception exception)
    {
        System.Diagnostics.Debug.WriteLine($"[{nameof(AzurLaneFileReader_Shizuku)}] Lost the Shizuku connection: {exception.Message}");
        _shizukuService.RefreshState();
        return new AzurLaneFileAccessUnavailableException(exception.Message, exception);
    }
}
