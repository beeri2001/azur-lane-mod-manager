using AzurLaneModManager.Core.AzurLaneFiles.Exceptions;
using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;

namespace AzurLaneModManager.MobileApp.ShizukuAccess.Files;

/// <summary>
/// Runs a file operation that talks to Shizuku, and turns the ways that can go wrong into file access exceptions.
/// Shared by the reader and the writer so both behave the same when Shizuku is unavailable or disappears.
/// </summary>
internal sealed class ShizukuFileCommandExecutor
{
    private readonly ShizukuService _shizukuService;

    public ShizukuFileCommandExecutor(ShizukuService shizukuService)
    {
        _shizukuService = shizukuService;
    }

    public async Task<T> ExecuteAsync<T>(Func<Task<T>> operation)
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

    /// <summary>
    /// Turns an exception from talking to Shizuku into the matching file access exception, the same way
    /// <see cref="ExecuteAsync{T}"/> does for the operation it runs. For exceptions from something ExecuteAsync
    /// already returned, such as reading further from an already-open stream, where ExecuteAsync's own catch
    /// blocks are no longer in scope.
    /// </summary>
    public Exception Translate(Exception exception)
    {
        if (exception is Android.OS.RemoteException or Java.Lang.SecurityException or Java.Lang.IllegalStateException)
            return ConnectionLost(exception);

        if (exception is IOException)
            return new AzurLaneFileOperationFailedException("read", exception.Message, innerException: exception);

        return exception;
    }

    // The connection or the permission went away underneath us: refresh the state so the app shows what happened.
    private AzurLaneFileAccessUnavailableException ConnectionLost(Exception exception)
    {
        System.Diagnostics.Debug.WriteLine($"[{nameof(ShizukuFileCommandExecutor)}] Lost the Shizuku connection: {exception.Message}");
        _shizukuService.RefreshState();
        return new AzurLaneFileAccessUnavailableException(exception.Message, exception);
    }
}
