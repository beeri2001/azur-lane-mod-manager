namespace AzurLaneModManager.Api.Tests.Support;

/// <summary>
/// A folder under the system temp directory, unique to one test, deleted when disposed.
/// </summary>
internal sealed class TemporaryDirectory : IDisposable
{
    public TemporaryDirectory()
    {
        string testsDirectory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "AzurLaneModManager.Api.Tests");
        Path = System.IO.Path.Combine(testsDirectory, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public void Dispose()
    {
        if (Directory.Exists(Path))
            Directory.Delete(Path, recursive: true);
    }
}
