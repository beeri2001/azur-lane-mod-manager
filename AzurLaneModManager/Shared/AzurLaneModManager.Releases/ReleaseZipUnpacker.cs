using System.IO.Compression;

namespace AzurLaneModManager.Releases;

/// <summary>
/// Unpacks one program's part of the release zip, its directory and its launcher, into its update directory, where its launcher swaps it in
///  (<see cref="LauncherArguments.ApplyUpdate"/>).
/// Every file is written to the disk before it returns, since the swap only renames them.
/// </summary>
public sealed class ReleaseZipUnpacker
{
    /// <summary>
    /// The limit to unpack a release with: well above a release's size, so only a damaged or hostile zip reaches it.
    /// </summary>
    public const long MaximumReleaseSize = 4L * 1024 * 1024 * 1024;

    private const char ZipSeparator = '/';
    private const int CopyBufferSize = 81920;

    private readonly long _maximumUnpackedSize;

    /// <param name="maximumUnpackedSize">The most bytes a program's part may hold unpacked.</param>
    public ReleaseZipUnpacker(long maximumUnpackedSize)
    {
        _maximumUnpackedSize = maximumUnpackedSize;
    }

    /// <summary>
    /// Unpacks <paramref name="program"/>'s part of the zip at <paramref name="zipPath"/> into its update directory in <paramref name="releaseDirectory"/>, in place of
    ///  what an earlier update left there.
    /// </summary>
    /// <returns>
    /// <see cref="ReleaseUnpackResult.Unpacked"/>, or why the zip was refused; the update directory is then deleted, except for an earlier swap that is not finished,
    ///  which only its launcher may finish or undo.
    /// </returns>
    /// <exception cref="IOException">
    /// What an earlier update left could not be deleted (another program holds a file in it), or a file could not be written (such as on a full disk); what was
    ///  unpacked is deleted where it can be.
    /// </exception>
    /// <exception cref="UnauthorizedAccessException">The zip cannot be read, or the update directory cannot be written.</exception>
    public ReleaseUnpackResult Unpack(string zipPath, string releaseDirectory, LaunchedProgram program)
    {
        string updateDirectory = Path.GetFullPath(Path.Combine(releaseDirectory, ReleaseLayout.UpdateDirectoryName, ReleaseLayout.ProgramDirectoryNames[program]));
        if (File.Exists(Path.Combine(updateDirectory, ReleaseLayout.SwapJournalFileName)))
            return ReleaseUnpackResult.SwapNotFinished;

        if (Directory.Exists(updateDirectory))
            Directory.Delete(updateDirectory, recursive: true);

        bool unpacked = false;
        try
        {
            ReleaseUnpackResult result = UnpackInto(zipPath, updateDirectory, program);
            unpacked = result == ReleaseUnpackResult.Unpacked;

            return result;
        }
        catch (InvalidDataException)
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

    // Checks the whole part before it writes a file, so a refused zip leaves nothing behind.
    private ReleaseUnpackResult UnpackInto(string zipPath, string updateDirectory, LaunchedProgram program)
    {
        string programDirectoryPrefix = $"{ReleaseLayout.ZipDirectoryName}{ZipSeparator}{ReleaseLayout.ProgramDirectoryNames[program]}{ZipSeparator}";
        string launcherEntryName = $"{ReleaseLayout.ZipDirectoryName}{ZipSeparator}{ReleaseLayout.LauncherFileNames[program]}";
        string programEntryName = programDirectoryPrefix + ReleaseLayout.ProgramFileNames[program];

        using ZipArchive zip = ZipFile.OpenRead(zipPath);
        IEnumerable<ZipArchiveEntry> query =
            from entry in zip.Entries
            where entry.FullName == launcherEntryName || entry.FullName.StartsWith(programDirectoryPrefix, StringComparison.Ordinal)
            select entry;

        List<ZipArchiveEntry> partEntries = query.ToList();
        if (!partEntries.Any(entry => entry.FullName == launcherEntryName) || !partEntries.Any(entry => entry.FullName == programEntryName))
            return ReleaseUnpackResult.PartMissing;

        Dictionary<ZipArchiveEntry, string> targetPaths = [];
        long unpackedSize = 0;
        foreach (ZipArchiveEntry entry in partEntries)
        {
            string relativePath = entry.FullName[(ReleaseLayout.ZipDirectoryName.Length + 1)..];
            string? targetPath = FindTargetPath(updateDirectory, relativePath);
            if (targetPath is null || !targetPath.StartsWith(updateDirectory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                return ReleaseUnpackResult.EntryOutsideDirectory;

            targetPaths[entry] = targetPath;
            unpackedSize += entry.Length;
        }

        if (unpackedSize > _maximumUnpackedSize)
            return ReleaseUnpackResult.TooLarge;

        foreach ((ZipArchiveEntry entry, string targetPath) in targetPaths)
            WriteEntry(entry, targetPath);

        return ReleaseUnpackResult.Unpacked;
    }

    // Null for an entry name that cannot be a path, such as one with a null character.
    private static string? FindTargetPath(string updateDirectory, string relativePath)
    {
        try
        {
            return Path.GetFullPath(Path.Combine(updateDirectory, relativePath));
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    // A directory entry has a name ending in the separator; a file entry's directory is created with it, as a zip need not list its directories.
    private static void WriteEntry(ZipArchiveEntry entry, string targetPath)
    {
        if (entry.FullName.EndsWith(ZipSeparator))
        {
            Directory.CreateDirectory(targetPath);
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);
        using Stream source = entry.Open();
        using FileStream target = new FileStream(targetPath, FileMode.Create, FileAccess.Write, FileShare.None);
        CopyAtMost(source, target, entry.Length);
        target.Flush(flushToDisk: true);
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
                throw new InvalidDataException("A zip entry holds more than its declared size.");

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
