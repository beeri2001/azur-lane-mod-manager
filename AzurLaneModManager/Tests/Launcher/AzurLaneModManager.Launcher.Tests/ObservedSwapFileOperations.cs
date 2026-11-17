namespace AzurLaneModManager.Launcher.Tests;

/// <summary>
/// Passes each file operation of a swap on to the real ones, counting them, so a test can stop or pause the swap before a given one, and see the ones that failed.
/// </summary>
internal sealed class ObservedSwapFileOperations : ISwapFileOperations
{
    private readonly ISwapFileOperations _inner;

    public ObservedSwapFileOperations(ISwapFileOperations inner)
    {
        _inner = inner;
    }

    /// <summary>
    /// Called with each operation's number (counted from 1, tries again included) before it runs.
    /// </summary>
    public Action<int> BeforeOperation { get; init; } = operationNumber => { };

    /// <summary>
    /// Called when an operation throws, before the exception goes on.
    /// </summary>
    public Action OnFailure { get; init; } = () => { };

    public int OperationCount { get; private set; }

    public int FailureCount { get; private set; }

    public void CopyFile(string sourcePath, string destinationPath) =>
        Observe(() => _inner.CopyFile(sourcePath, destinationPath));

    public void MoveFile(string sourcePath, string destinationPath) =>
        Observe(() => _inner.MoveFile(sourcePath, destinationPath));

    public void MoveDirectory(string sourcePath, string destinationPath) =>
        Observe(() => _inner.MoveDirectory(sourcePath, destinationPath));

    public void DeleteFile(string path) =>
        Observe(() => _inner.DeleteFile(path));

    public void DeleteDirectory(string path) =>
        Observe(() => _inner.DeleteDirectory(path));

    private void Observe(Action operation)
    {
        OperationCount++;
        BeforeOperation(OperationCount);
        try
        {
            operation();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            FailureCount++;
            OnFailure();
            throw;
        }
    }
}
