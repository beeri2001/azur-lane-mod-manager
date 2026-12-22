using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.Releases;

namespace AzurLaneModManager.Api.Server;

/// <summary>
/// The Linux release a mod server on its own runs from, when it can update itself.
/// </summary>
public sealed class StandaloneRelease
{
    public string ReleaseDirectory { get; }

    /// <summary>
    /// The kind of release file for the system the mod server runs on (<see cref="ReleaseFileKinds"/>).
    /// </summary>
    public string UpdateFileKind { get; }

    private StandaloneRelease(string releaseDirectory, string updateFileKind)
    {
        ReleaseDirectory = releaseDirectory;
        UpdateFileKind = updateFileKind;
    }

    public static class Factory
    {
        private static readonly IReadOnlyDictionary<string, string> FileKindsByRuntime = new Dictionary<string, string>
        {
            ["linux-arm64"] = ReleaseFileKinds.ApiLinuxArm64,
            ["linux-x64"] = ReleaseFileKinds.ApiLinuxX64
        };

        /// <summary>
        /// The release of the mod server in <paramref name="programDirectory"/>.
        /// Null when it cannot update itself: its start script did not start it (<paramref name="startedByScript"/>, the value of
        ///  <see cref="StartScript.StartedByScriptVariable"/>, is empty), it does not run from a release, or a release has no file for the system
        ///  <paramref name="runtimeIdentifier"/> names.
        /// </summary>
        public static StandaloneRelease? Find(string programDirectory, string? startedByScript, string runtimeIdentifier)
        {
            if (string.IsNullOrEmpty(startedByScript) || !FileKindsByRuntime.TryGetValue(runtimeIdentifier, out string? updateFileKind))
                return null;

            string? releaseDirectory = new ReleaseDirectoryLocator().Find(programDirectory, LaunchedProgram.LinuxModServer);

            return releaseDirectory is null ? null : new StandaloneRelease(releaseDirectory, updateFileKind);
        }

        /// <summary>
        /// The start script of the release the mod server in <paramref name="programDirectory"/> runs from, when that script did not start it.
        /// Null when it did (<paramref name="startedByScript"/>, as for <see cref="Find"/>), or there is no such release for the system
        ///  <paramref name="runtimeIdentifier"/> names.
        /// </summary>
        public static string? FindSkippedStartScript(string programDirectory, string? startedByScript, string runtimeIdentifier)
        {
            if (!string.IsNullOrEmpty(startedByScript) || !FileKindsByRuntime.ContainsKey(runtimeIdentifier))
                return null;

            string? releaseDirectory = new ReleaseDirectoryLocator().Find(programDirectory, LaunchedProgram.LinuxModServer);

            return releaseDirectory is null ? null : Path.Combine(releaseDirectory, ReleaseLayout.LauncherFileNames[LaunchedProgram.LinuxModServer]);
        }
    }
}
