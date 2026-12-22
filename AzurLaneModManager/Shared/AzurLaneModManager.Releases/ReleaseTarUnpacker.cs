using System.Formats.Tar;
using System.IO.Compression;

namespace AzurLaneModManager.Releases;

/// <summary>
/// Unpacks a program's part of a release's tar.gz, the Linux downloads: unlike a zip, it says which files are programs.
/// </summary>
public sealed class ReleaseTarUnpacker : ReleaseUnpacker
{
    private static readonly IReadOnlyDictionary<TarEntryType, ReleaseArchiveEntryKind> KindsByTarType = new Dictionary<TarEntryType, ReleaseArchiveEntryKind>
    {
        [TarEntryType.RegularFile] = ReleaseArchiveEntryKind.File,
        [TarEntryType.V7RegularFile] = ReleaseArchiveEntryKind.File,
        [TarEntryType.Directory] = ReleaseArchiveEntryKind.Directory
    };

    /// <param name="maximumUnpackedSize">The most bytes a program's part may hold unpacked.</param>
    public ReleaseTarUnpacker(long maximumUnpackedSize)
        : base(maximumUnpackedSize)
    {
    }

    private protected override IEnumerable<ReleaseArchiveEntry> ReadEntries(string archivePath)
    {
        using FileStream file = File.OpenRead(archivePath);
        using GZipStream gzip = new GZipStream(file, CompressionMode.Decompress);
        using TarReader tar = new TarReader(gzip);
        while (tar.GetNextEntry() is TarEntry entry)
        {
            ReleaseArchiveEntryKind kind = KindsByTarType.GetValueOrDefault(entry.EntryType, ReleaseArchiveEntryKind.Other);

            // An empty file has no stream.
            yield return new ReleaseArchiveEntry(entry.Name, kind, entry.Length, entry.Mode.HasFlag(UnixFileMode.UserExecute), () => entry.DataStream ?? Stream.Null);
        }
    }
}
