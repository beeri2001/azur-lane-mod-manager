using System.Formats.Tar;
using System.IO.Compression;
using System.Text;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Releases.Tests;

public sealed class ReleaseTarUnpackerTests : IDisposable
{
    private const string ScriptEntry = "AzurLaneModManager/azurlanemodmanager-api.sh";
    private const string ProgramEntry = "AzurLaneModManager/Api/AzurLaneModManager.Api";
    private const string SettingsEntry = "AzurLaneModManager/Api/appsettings.json";
    private const string LibraryEntry = "AzurLaneModManager/Api/Libraries/api.dll";
    private const string ReadMeEntry = "AzurLaneModManager/README.md";
    private const long NoLimit = long.MaxValue;

    private const UnixFileMode PlainFileMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead;
    private const UnixFileMode ExecutableFileMode = PlainFileMode | UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;

    // In ordinal order, as FilesIn lists them.
    private static readonly IReadOnlyList<string> PartFiles =
        [Path.Combine("Api", "AzurLaneModManager.Api"), Path.Combine("Api", "Libraries", "api.dll"), Path.Combine("Api", "appsettings.json"), "azurlanemodmanager-api.sh"];

    private readonly TemporaryDirectory _directory = new TemporaryDirectory();

    private string ReleaseDirectory => Path.Combine(_directory.Path, "release");
    private string UpdateDirectory => Path.Combine(ReleaseDirectory, "Update", "Api");
    private string ArchivePath => Path.Combine(_directory.Path, "release.tar.gz");

    [Fact]
    public void TheModServersPartIsUnpackedIntoItsUpdateDirectory()
    {
        CreateArchive(WholeRelease());

        ReleaseUnpackResult result = Unpack();

        Assert.Equal(ReleaseUnpackResult.Unpacked, result);
        Assert.Equal(PartFiles, FilesIn(UpdateDirectory));
        Assert.Equal(LibraryEntry, File.ReadAllText(Path.Combine(UpdateDirectory, "Api", "Libraries", "api.dll")));
    }

    // Without the mark, Linux refuses to start the new version.
    [Fact]
    public void TheProgramAndTheScriptStayExecutableAndNothingElseIs()
    {
        Assert.SkipUnless(!OperatingSystem.IsWindows(),"Windows does not mark files as executable.");
        CreateArchive(WholeRelease());

        Unpack();

        Assert.True(IsExecutable(Path.Combine(UpdateDirectory, "Api", "AzurLaneModManager.Api")));
        Assert.True(IsExecutable(Path.Combine(UpdateDirectory, "azurlanemodmanager-api.sh")));
        Assert.False(IsExecutable(Path.Combine(UpdateDirectory, "Api", "appsettings.json")));
        Assert.False(IsExecutable(Path.Combine(UpdateDirectory, "Api", "Libraries", "api.dll")));
    }

    [Fact]
    public void WhatAnEarlierUpdateLeftIsReplaced()
    {
        CreateArchive(WholeRelease());
        WriteFile(Path.Combine(UpdateDirectory, "Api", "left-behind.dll"), "left behind");

        ReleaseUnpackResult result = Unpack();

        Assert.Equal(ReleaseUnpackResult.Unpacked, result);
        Assert.Equal(PartFiles, FilesIn(UpdateDirectory));
    }

    [Theory]
    [InlineData(ScriptEntry)]
    [InlineData(ProgramEntry)]
    public void AnArchiveWithoutTheScriptOrTheProgramIsRefused(string missingEntry)
    {
        CreateArchive(from entry in WholeRelease() where entry.Name != missingEntry select entry);

        ReleaseUnpackResult result = Unpack();

        Assert.Equal(ReleaseUnpackResult.PartMissing, result);
        Assert.False(Directory.Exists(UpdateDirectory));
    }

    [Fact]
    public void AnArchiveWithAnEntryOutsideTheUpdateDirectoryIsRefused()
    {
        CreateArchive([.. WholeRelease(), CreateFile("AzurLaneModManager/Api/../../../outside.txt", PlainFileMode)]);

        ReleaseUnpackResult result = Unpack();

        Assert.Equal(ReleaseUnpackResult.EntryOutsideDirectory, result);
        Assert.False(Directory.Exists(UpdateDirectory));
        Assert.Empty(Directory.EnumerateFiles(_directory.Path, "outside.txt", SearchOption.AllDirectories));
    }

    // A release holds no links; one could point outside the update directory, and a later entry be written through it.
    [Theory]
    [InlineData(TarEntryType.SymbolicLink)]
    [InlineData(TarEntryType.HardLink)]
    public void AnArchiveWithALinkIsRefused(TarEntryType linkType)
    {
        PaxTarEntry link = new PaxTarEntry(linkType, "AzurLaneModManager/Api/link") { LinkName = "../../../.." };
        CreateArchive([.. WholeRelease(), link]);

        ReleaseUnpackResult result = Unpack();

        Assert.Equal(ReleaseUnpackResult.Damaged, result);
        Assert.False(Directory.Exists(UpdateDirectory));
    }

    [Fact]
    public void APartLargerThanTheLimitIsRefused()
    {
        CreateArchive(WholeRelease());
        long partSize = Encoding.UTF8.GetByteCount(ScriptEntry + ProgramEntry + SettingsEntry + LibraryEntry);

        ReleaseUnpackResult tooLarge = new ReleaseTarUnpacker(partSize - 1).Unpack(ArchivePath, ReleaseDirectory, LaunchedProgram.LinuxModServer);
        bool keptAnything = Directory.Exists(UpdateDirectory);
        ReleaseUnpackResult justFits = new ReleaseTarUnpacker(partSize).Unpack(ArchivePath, ReleaseDirectory, LaunchedProgram.LinuxModServer);

        Assert.Equal(ReleaseUnpackResult.TooLarge, tooLarge);
        Assert.False(keptAnything);
        Assert.Equal(ReleaseUnpackResult.Unpacked, justFits);
    }

    [Fact]
    public void ADirectoryEntryBecomesADirectory()
    {
        CreateArchive([new PaxTarEntry(TarEntryType.Directory, "AzurLaneModManager/Api/Empty/"), .. WholeRelease()]);

        ReleaseUnpackResult result = Unpack();

        Assert.Equal(ReleaseUnpackResult.Unpacked, result);
        Assert.True(Directory.Exists(Path.Combine(UpdateDirectory, "Api", "Empty")));
    }

    // The start script finishes it at the next start; until then its directories hold the only copy of the old version and its settings.
    [Fact]
    public void AnEarlierSwapThatIsNotFinishedIsLeftAlone()
    {
        CreateArchive(WholeRelease());
        WriteFile(Path.Combine(UpdateDirectory, "swap-journal.txt"), "swapping");
        WriteFile(Path.Combine(UpdateDirectory, "Previous", "Api", "appsettings.json"), "the user's settings");

        ReleaseUnpackResult result = Unpack();

        Assert.Equal(ReleaseUnpackResult.SwapNotFinished, result);
        Assert.Equal([Path.Combine("Previous", "Api", "appsettings.json"), "swap-journal.txt"], FilesIn(UpdateDirectory));
    }

    [Fact]
    public void AFileThatIsNotATarGzIsRefusedAsDamaged()
    {
        WriteFile(ArchivePath, "not a tar.gz");

        Assert.Equal(ReleaseUnpackResult.Damaged, Unpack());
        Assert.False(Directory.Exists(UpdateDirectory));
    }

    [Fact]
    public void AGzipThatHoldsNoTarIsRefusedAsDamaged()
    {
        using (GZipStream gzip = new GZipStream(File.Create(ArchivePath), CompressionLevel.Fastest))
            gzip.Write(Encoding.UTF8.GetBytes(new string('x', 2000)));

        Assert.Equal(ReleaseUnpackResult.Damaged, Unpack());
        Assert.False(Directory.Exists(UpdateDirectory));
    }

    // Cut off in the middle of the program, the largest file.
    [Fact]
    public void AnArchiveThatIsCutOffIsRefusedAsDamaged()
    {
        byte[] programContent = new byte[200_000];
        new Random(1).NextBytes(programContent);
        PaxTarEntry program = new PaxTarEntry(TarEntryType.RegularFile, ProgramEntry) { Mode = ExecutableFileMode, DataStream = new MemoryStream(programContent) };
        CreateArchive([CreateFile(ScriptEntry, ExecutableFileMode), program]);
        using (FileStream archive = File.OpenWrite(ArchivePath))
            archive.SetLength(archive.Length / 2);

        Assert.Equal(ReleaseUnpackResult.Damaged, Unpack());
        Assert.False(Directory.Exists(UpdateDirectory));
    }

    public void Dispose() =>
        _directory.Dispose();

    private static IEnumerable<PaxTarEntry> WholeRelease() =>
    [
        CreateFile(ScriptEntry, ExecutableFileMode),
        CreateFile(ProgramEntry, ExecutableFileMode),
        CreateFile(SettingsEntry, PlainFileMode),
        CreateFile(LibraryEntry, PlainFileMode),
        CreateFile(ReadMeEntry, PlainFileMode)
    ];

    // Each file holds its own name, so its size is the length of its name.
    private static PaxTarEntry CreateFile(string name, UnixFileMode mode) =>
        new PaxTarEntry(TarEntryType.RegularFile, name) { Mode = mode, DataStream = new MemoryStream(Encoding.UTF8.GetBytes(name)) };

    private static bool IsExecutable(string path) =>
        !OperatingSystem.IsWindows() && File.GetUnixFileMode(path).HasFlag(UnixFileMode.UserExecute);

    private static void WriteFile(string path, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    private static IReadOnlyList<string> FilesIn(string directory)
    {
        IEnumerable<string> query =
            from path in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)
            select Path.GetRelativePath(directory, path);

        List<string> files = query.ToList();
        files.Sort(StringComparer.Ordinal);

        return files;
    }

    private ReleaseUnpackResult Unpack() =>
        new ReleaseTarUnpacker(NoLimit).Unpack(ArchivePath, ReleaseDirectory, LaunchedProgram.LinuxModServer);

    private void CreateArchive(IEnumerable<PaxTarEntry> entries)
    {
        using GZipStream gzip = new GZipStream(File.Create(ArchivePath), CompressionLevel.Fastest);
        using TarWriter tar = new TarWriter(gzip);
        foreach (PaxTarEntry entry in entries)
            tar.WriteEntry(entry);
    }
}
