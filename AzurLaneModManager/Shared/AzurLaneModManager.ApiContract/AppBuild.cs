using System.Reflection;

namespace AzurLaneModManager.ApiContract;

/// <summary>
/// The build this program is. The apps and the Api share models, routes and the storage layout, so an app only works
/// with an Api built from the same commit.
/// </summary>
public sealed class AppBuild
{
    /// <summary>
    /// The commit this build was created from, as the build wrote it after the "+" of the informational version; null for
    /// a build created outside a git repository.
    /// </summary>
    public string? Commit { get; }

    public AppBuild()
    {
        Commit = ReadCommit();
    }

    private static string? ReadCommit()
    {
        string? version = typeof(AppBuild).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (version is null)
            return null;

        int separatorIndex = version.IndexOf('+');

        return separatorIndex < 0 ? null : version[(separatorIndex + 1)..];
    }
}
