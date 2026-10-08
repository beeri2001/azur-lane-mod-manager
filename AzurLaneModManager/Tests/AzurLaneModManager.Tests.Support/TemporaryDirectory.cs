using System.Reflection;

namespace AzurLaneModManager.Tests.Support;

/// <summary>
/// A directory under the system temp directory, unique to one test, deleted when disposed. Each test project's
/// directories are grouped under a directory named after its test assembly.
/// </summary>
public sealed class TemporaryDirectory : IDisposable
{
    private const string FallbackGroupName = "AzurLaneModManager.Tests";

    public TemporaryDirectory()
    {
        string groupName = Assembly.GetEntryAssembly()?.GetName().Name ?? FallbackGroupName;
        string testsDirectory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), groupName);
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
