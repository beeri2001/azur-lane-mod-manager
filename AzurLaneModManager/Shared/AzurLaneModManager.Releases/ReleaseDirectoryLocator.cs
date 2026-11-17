namespace AzurLaneModManager.Releases;

/// <summary>
/// Where the release directory is, seen from one of its programs: only a program that runs from a release has a launcher to update it.
/// </summary>
public sealed class ReleaseDirectoryLocator
{
    /// <summary>
    /// The release directory of <paramref name="program"/> running from <paramref name="programDirectory"/>: the directory above it, when the program's directory has
    ///  its name in the release and its launcher is there.
    /// Null for a build from the source code, or a program moved out of its release.
    /// </summary>
    public string? Find(string programDirectory, LaunchedProgram program)
    {
        string fullProgramDirectory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(programDirectory));
        if (!string.Equals(Path.GetFileName(fullProgramDirectory), ReleaseLayout.ProgramDirectoryNames[program], StringComparison.OrdinalIgnoreCase))
            return null;

        string? releaseDirectory = Path.GetDirectoryName(fullProgramDirectory);
        if (releaseDirectory is null)
            return null;

        return File.Exists(Path.Combine(releaseDirectory, ReleaseLayout.LauncherFileNames[program])) ? releaseDirectory : null;
    }
}
