using System.IO.Compression;

namespace AzurLaneModManager.Releases;

/// <summary>
/// Unpacks a program's part of the release zip, the Windows download.
/// </summary>
public sealed class ReleaseZipUnpacker : ReleaseUnpacker
{
    /// <param name="maximumUnpackedSize">The most bytes a program's part may hold unpacked.</param>
    public ReleaseZipUnpacker(long maximumUnpackedSize)
        : base(maximumUnpackedSize)
    {
    }

    private protected override IEnumerable<ReleaseArchiveEntry> ReadEntries(string archivePath)
    {
        using ZipArchive zip = ZipFile.OpenRead(archivePath);
        foreach (ZipArchiveEntry entry in zip.Entries)
        {
            // A directory entry has a name ending in the separator.
            ReleaseArchiveEntryKind kind = entry.FullName.EndsWith(ArchiveSeparator) ? ReleaseArchiveEntryKind.Directory : ReleaseArchiveEntryKind.File;

            yield return new ReleaseArchiveEntry(entry.FullName, kind, entry.Length, isExecutable: false, entry.Open);
        }
    }
}
