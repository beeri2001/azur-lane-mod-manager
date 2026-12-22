namespace AzurLaneModManager.Releases;

/// <summary>
/// Unpacks one program's part of a release's archive, its directory and its launcher, into its update directory, where its launcher swaps it in
///  (<see cref="LauncherArguments.ApplyUpdate"/>, or <see cref="StartScript.UpdateRequestedExitCode"/> on Linux).
/// Every file is written to the disk before it returns, since the swap only renames them.
/// </summary>
public abstract class ReleaseUnpacker
{
    /// <summary>
    /// The limit to unpack a release with: well above a release's size, so only a damaged or hostile archive reaches it.
    /// </summary>
    public const long MaximumReleaseSize = 4L * 1024 * 1024 * 1024;

    private protected const char ArchiveSeparator = '/';

    private const int CopyBufferSize = 81920;

    // What a program needs to be started by anyone who can read it; the owner can also replace it.
    private const UnixFileMode ExecutableFileMode =
        UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
        | UnixFileMode.GroupRead | UnixFileMode.GroupExecute
        | UnixFileMode.OtherRead | UnixFileMode.OtherExecute;

    private readonly long _maximumUnpackedSize;

    private protected ReleaseUnpacker(long maximumUnpackedSize)
    {
        _maximumUnpackedSize = maximumUnpackedSize;
    }

    /// <summary>
    /// Unpacks <paramref name="program"/>'s part of the archive at <paramref name="archivePath"/> into its update directory in <paramref name="releaseDirectory"/>, in
    ///  place of what an earlier update left there.
    /// </summary>
    /// <returns>
    /// <see cref="ReleaseUnpackResult.Unpacked"/>, or why the archive was refused; the update directory is then deleted, except for an earlier swap that is not
    ///  finished, which only its launcher may finish or undo.
    /// </returns>
    /// <exception cref="IOException">
    /// What an earlier update left could not be deleted (another program holds a file in it), or a file could not be written (such as on a full disk); what was
    ///  unpacked is deleted where it can be.
    /// </exception>
    /// <exception cref="UnauthorizedAccessException">The archive cannot be read, or the update directory cannot be written.</exception>
    public ReleaseUnpackResult Unpack(string archivePath, string releaseDirectory, LaunchedProgram program)
    {
        string updateDirectory = Path.GetFullPath(Path.Combine(releaseDirectory, ReleaseLayout.UpdateDirectoryName, ReleaseLayout.ProgramDirectoryNames[program]));
        if (File.Exists(Path.Combine(updateDirectory, ReleaseLayout.SwapJournalFileName)))
            return ReleaseUnpackResult.SwapNotFinished;

        if (Directory.Exists(updateDirectory))
            Directory.Delete(updateDirectory, recursive: true);

        bool unpacked = false;
        try
        {
            ReleaseUnpackResult result = UnpackInto(archivePath, updateDirectory, program);
            unpacked = result == ReleaseUnpackResult.Unpacked;

            return result;
        }
        catch (Exception exception) when (exception is InvalidDataException or EndOfStreamException)
        {
            return ReleaseUnpackResult.Damaged;
        }
        finally
        {
            if (!unpacked)
                TryDeleteUpdateDirectory(updateDirectory);
        }
    }

    /// <summary>
    /// Deletes what was unpacked for <paramref name="program"/>, except for an earlier swap that is not finished, which only its launcher may finish or undo.
    /// A file another program still holds stays behind, for the next unpacking.
    /// </summary>
    public void Discard(string releaseDirectory, LaunchedProgram program)
    {
        string updateDirectory = Path.GetFullPath(Path.Combine(releaseDirectory, ReleaseLayout.UpdateDirectoryName, ReleaseLayout.ProgramDirectoryNames[program]));
        if (!File.Exists(Path.Combine(updateDirectory, ReleaseLayout.SwapJournalFileName)))
            TryDeleteUpdateDirectory(updateDirectory);
    }

    /// <summary>
    /// Reads the entries of the archive at <paramref name="archivePath"/> from its start, each time it is asked to.
    /// </summary>
    /// <exception cref="InvalidDataException">The file is not such an archive, or it is damaged.</exception>
    /// <exception cref="EndOfStreamException">The archive is cut off.</exception>
    private protected abstract IEnumerable<ReleaseArchiveEntry> ReadEntries(string archivePath);

    // Checks the whole part before it writes a file, so a refused archive leaves nothing behind.
    private ReleaseUnpackResult UnpackInto(string archivePath, string updateDirectory, LaunchedProgram program)
    {
        string launcherEntryName = GetLauncherEntryName(program);
        string programEntryName = GetProgramDirectoryPrefix(program) + ReleaseLayout.ProgramFileNames[program];

        List<ReleaseArchiveEntry> partEntries = ReadPart(archivePath, program).ToList();
        if (!partEntries.Any(entry => entry.Name == launcherEntryName) || !partEntries.Any(entry => entry.Name == programEntryName))
            return ReleaseUnpackResult.PartMissing;

        if (partEntries.Any(entry => entry.Kind == ReleaseArchiveEntryKind.Other))
            return ReleaseUnpackResult.Damaged;

        if (partEntries.Any(entry => FindTargetPath(updateDirectory, entry) is null))
            return ReleaseUnpackResult.EntryOutsideDirectory;

        // Counted down, since the sizes an archive declares can add up to more than a number holds.
        long remainingSize = _maximumUnpackedSize;
        foreach (ReleaseArchiveEntry entry in partEntries)
        {
            if (entry.Length > remainingSize)
                return ReleaseUnpackResult.TooLarge;

            remainingSize -= entry.Length;
        }

        // Read again, since a tar gives an entry's content only while it is at that entry.
        foreach (ReleaseArchiveEntry entry in ReadPart(archivePath, program))
        {
            string targetPath = FindTargetPath(updateDirectory, entry)
                ?? throw new InvalidDataException("The archive changed while it was unpacked.");

            WriteEntry(entry, targetPath);
        }

        return ReleaseUnpackResult.Unpacked;
    }

    private IEnumerable<ReleaseArchiveEntry> ReadPart(string archivePath, LaunchedProgram program)
    {
        string programDirectoryPrefix = GetProgramDirectoryPrefix(program);
        string launcherEntryName = GetLauncherEntryName(program);

        return
            from entry in ReadEntries(archivePath)
            where entry.Name == launcherEntryName || entry.Name.StartsWith(programDirectoryPrefix, StringComparison.Ordinal)
            select entry;
    }

    private static string GetLauncherEntryName(LaunchedProgram program) =>
        $"{ReleaseLayout.ArchiveDirectoryName}{ArchiveSeparator}{ReleaseLayout.LauncherFileNames[program]}";

    private static string GetProgramDirectoryPrefix(LaunchedProgram program) =>
        $"{ReleaseLayout.ArchiveDirectoryName}{ArchiveSeparator}{ReleaseLayout.ProgramDirectoryNames[program]}{ArchiveSeparator}";

    // Null for an entry that would land outside the update directory, or whose name cannot be a path, such as one with a null character.
    private static string? FindTargetPath(string updateDirectory, ReleaseArchiveEntry entry)
    {
        string relativePath = entry.Name[(ReleaseLayout.ArchiveDirectoryName.Length + 1)..];
        string targetPath;
        try
        {
            targetPath = Path.GetFullPath(Path.Combine(updateDirectory, relativePath));
        }
        catch (ArgumentException)
        {
            return null;
        }

        return targetPath.StartsWith(updateDirectory + Path.DirectorySeparatorChar, StringComparison.Ordinal) ? targetPath : null;
    }

    // A file entry's directory is created with it, as an archive need not list its directories.
    private static void WriteEntry(ReleaseArchiveEntry entry, string targetPath)
    {
        if (entry.Kind == ReleaseArchiveEntryKind.Directory)
        {
            Directory.CreateDirectory(targetPath);
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);
        using (Stream source = entry.Open())
        using (FileStream target = new FileStream(targetPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            CopyAtMost(source, target, entry.Length);
            target.Flush(flushToDisk: true);
        }

        // Only the mark itself is taken from the archive, never its other permissions.
        if (entry.IsExecutable && !OperatingSystem.IsWindows())
            File.SetUnixFileMode(targetPath, ExecutableFileMode);
    }

    // The size the entry declares is what was checked against the limit, so an entry that unpacks to more is refused as damaged (an InvalidDataException).
    private static void CopyAtMost(Stream source, Stream target, long declaredSize)
    {
        byte[] buffer = new byte[CopyBufferSize];
        long copied = 0;
        int read;
        while ((read = source.Read(buffer)) > 0)
        {
            copied += read;
            if (copied > declaredSize)
                throw new InvalidDataException("An archive entry holds more than its declared size.");

            target.Write(buffer, 0, read);
        }
    }

    // A file another program still holds stays behind; the next unpacking deletes it, or stops when it cannot.
    // The directory that holds each program's update directory goes too when nothing else is in it (not recursive: the other program's update can be in it).
    private static void TryDeleteUpdateDirectory(string updateDirectory)
    {
        try
        {
            if (Directory.Exists(updateDirectory))
                Directory.Delete(updateDirectory, recursive: true);

            string topUpdateDirectory = Path.GetDirectoryName(updateDirectory)!;
            if (Directory.Exists(topUpdateDirectory) && !Directory.EnumerateFileSystemEntries(topUpdateDirectory).Any())
                Directory.Delete(topUpdateDirectory, recursive: false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }
}
