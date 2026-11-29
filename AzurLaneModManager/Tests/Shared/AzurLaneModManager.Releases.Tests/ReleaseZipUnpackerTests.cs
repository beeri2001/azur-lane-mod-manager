using System.IO.Compression;
using System.Text;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Releases.Tests;

public sealed class ReleaseZipUnpackerTests : IDisposable
{
    private const string DesktopLauncherEntry = "AzurLaneModManager/AzurLaneModManager - Desktop.exe";
    private const string ApiLauncherEntry = "AzurLaneModManager/AzurLaneModManager - Api.exe";
    private const string DesktopAppEntry = "AzurLaneModManager/DesktopApp/AzurLaneModManager.DesktopApp.exe";
    private const string DesktopAppLibraryEntry = "AzurLaneModManager/DesktopApp/Libraries/desktop.dll";
    private const string TrayProgramEntry = "AzurLaneModManager/Api/AzurLaneModManager.Api.Tray.exe";
    private const string TrayProgramSettingsEntry = "AzurLaneModManager/Api/appsettings.json";
    private const string TrayProgramLibraryEntry = "AzurLaneModManager/Api/Libraries/api.dll";
    private const string ReadMeEntry = "AzurLaneModManager/README.md";
    private const long NoLimit = long.MaxValue;

    // In ordinal order, as FilesIn lists them.
    private static readonly IReadOnlyList<string> ApiPartFiles =
        [Path.Combine("Api", "AzurLaneModManager.Api.Tray.exe"), Path.Combine("Api", "Libraries", "api.dll"), Path.Combine("Api", "appsettings.json"), "AzurLaneModManager - Api.exe"];

    private readonly TemporaryDirectory _directory = new TemporaryDirectory();

    private string ReleaseDirectory => Path.Combine(_directory.Path, "release");
    private string ApiUpdateDirectory => Path.Combine(ReleaseDirectory, "Update", "Api");
    private string DesktopUpdateDirectory => Path.Combine(ReleaseDirectory, "Update", "DesktopApp");
    private string ZipPath => Path.Combine(_directory.Path, "release.zip");

    [Fact]
    public void TheModServersPartIsUnpackedIntoItsUpdateDirectory()
    {
        CreateZip(WholeRelease());

        ReleaseUnpackResult result = new ReleaseZipUnpacker(NoLimit).Unpack(ZipPath, ReleaseDirectory, LaunchedProgram.ModServer);

        Assert.Equal(ReleaseUnpackResult.Unpacked, result);
        Assert.Equal(
            ApiPartFiles,
            FilesIn(ApiUpdateDirectory));
        Assert.Equal(TrayProgramLibraryEntry, File.ReadAllText(Path.Combine(ApiUpdateDirectory, "Api", "Libraries", "api.dll")));
        Assert.False(Directory.Exists(DesktopUpdateDirectory));
    }

    [Fact]
    public void TheDesktopAppsPartIsUnpackedIntoItsUpdateDirectory()
    {
        CreateZip(WholeRelease());

        ReleaseUnpackResult result = new ReleaseZipUnpacker(NoLimit).Unpack(ZipPath, ReleaseDirectory, LaunchedProgram.DesktopApp);

        Assert.Equal(ReleaseUnpackResult.Unpacked, result);
        Assert.Equal(
            ["AzurLaneModManager - Desktop.exe", Path.Combine("DesktopApp", "AzurLaneModManager.DesktopApp.exe"), Path.Combine("DesktopApp", "Libraries", "desktop.dll")],
            FilesIn(DesktopUpdateDirectory));
        Assert.False(Directory.Exists(ApiUpdateDirectory));
    }

    // A file an earlier update left (a swap undone, or an update unpacked but never applied) is not mixed into the new one.
    [Fact]
    public void WhatAnEarlierUpdateLeftIsReplaced()
    {
        CreateZip(WholeRelease());
        WriteFile(Path.Combine(ApiUpdateDirectory, "Api", "left-behind.dll"), "left behind");
        WriteFile(Path.Combine(ApiUpdateDirectory, "Previous", "Api", "AzurLaneModManager.Api.Tray.exe"), "old program");

        ReleaseUnpackResult result = new ReleaseZipUnpacker(NoLimit).Unpack(ZipPath, ReleaseDirectory, LaunchedProgram.ModServer);

        Assert.Equal(ReleaseUnpackResult.Unpacked, result);
        Assert.Equal(
            ApiPartFiles,
            FilesIn(ApiUpdateDirectory));
    }

    // The two programs update one after the other: unpacking one leaves the other's update alone.
    [Fact]
    public void TheOtherProgramsUpdateIsLeftAlone()
    {
        CreateZip(WholeRelease());
        WriteFile(Path.Combine(DesktopUpdateDirectory, "AzurLaneModManager - Desktop.exe"), "the desktop app's new launcher");

        new ReleaseZipUnpacker(NoLimit).Unpack(ZipPath, ReleaseDirectory, LaunchedProgram.ModServer);

        Assert.Equal(["AzurLaneModManager - Desktop.exe"], FilesIn(DesktopUpdateDirectory));
    }

    [Theory]
    [InlineData(ApiLauncherEntry)]
    [InlineData(TrayProgramEntry)]
    public void AZipWithoutTheLauncherOrTheProgramIsRefused(string missingEntry)
    {
        CreateZip(from entry in WholeRelease() where entry != missingEntry select entry);

        ReleaseUnpackResult result = new ReleaseZipUnpacker(NoLimit).Unpack(ZipPath, ReleaseDirectory, LaunchedProgram.ModServer);

        Assert.Equal(ReleaseUnpackResult.PartMissing, result);
        Assert.False(Directory.Exists(ApiUpdateDirectory));
    }

    [Theory]
    [InlineData("AzurLaneModManager/Api/../../../outside.txt")]
    [InlineData("AzurLaneModManager/Api/Libraries/../../../../outside.txt")]
    public void AZipWithAnEntryOutsideTheUpdateDirectoryIsRefused(string outsideEntry)
    {
        CreateZip([.. WholeRelease(), outsideEntry]);

        ReleaseUnpackResult result = new ReleaseZipUnpacker(NoLimit).Unpack(ZipPath, ReleaseDirectory, LaunchedProgram.ModServer);

        Assert.Equal(ReleaseUnpackResult.EntryOutsideDirectory, result);
        Assert.False(Directory.Exists(ApiUpdateDirectory));
        Assert.Empty(from path in Directory.EnumerateFiles(_directory.Path, "outside.txt", SearchOption.AllDirectories) select path);
    }

    [Fact]
    public void AZipWithAnEntryNameThatCannotBeAPathIsRefused()
    {
        CreateZip([.. WholeRelease(), "AzurLaneModManager/Api/not\0a-path.txt"]);

        ReleaseUnpackResult result = new ReleaseZipUnpacker(NoLimit).Unpack(ZipPath, ReleaseDirectory, LaunchedProgram.ModServer);

        Assert.Equal(ReleaseUnpackResult.EntryOutsideDirectory, result);
        Assert.False(Directory.Exists(ApiUpdateDirectory));
    }

    // Only the program's own part counts: the other program's files are not unpacked.
    [Fact]
    public void APartLargerThanTheLimitIsRefused()
    {
        CreateZip(WholeRelease());
        long apiPartSize = Encoding.UTF8.GetByteCount(ApiLauncherEntry + TrayProgramEntry + TrayProgramSettingsEntry + TrayProgramLibraryEntry);

        ReleaseUnpackResult tooLarge = new ReleaseZipUnpacker(apiPartSize - 1).Unpack(ZipPath, ReleaseDirectory, LaunchedProgram.ModServer);
        bool keptAnything = Directory.Exists(ApiUpdateDirectory);
        ReleaseUnpackResult justFits = new ReleaseZipUnpacker(apiPartSize).Unpack(ZipPath, ReleaseDirectory, LaunchedProgram.ModServer);

        Assert.Equal(ReleaseUnpackResult.TooLarge, tooLarge);
        Assert.False(keptAnything);
        Assert.Equal(ReleaseUnpackResult.Unpacked, justFits);
    }

    // A zip may list a directory of its own, also an empty one.
    [Fact]
    public void ADirectoryEntryBecomesADirectory()
    {
        CreateZip([.. WholeRelease(), "AzurLaneModManager/Api/Empty/"]);

        ReleaseUnpackResult result = new ReleaseZipUnpacker(NoLimit).Unpack(ZipPath, ReleaseDirectory, LaunchedProgram.ModServer);

        Assert.Equal(ReleaseUnpackResult.Unpacked, result);
        Assert.True(Directory.Exists(Path.Combine(ApiUpdateDirectory, "Api", "Empty")));
    }

    // A swap that a power cut interrupted is finished or undone by its launcher; until then its directories hold the only copy of the old version and its settings.
    [Fact]
    public void AnEarlierSwapThatIsNotFinishedIsLeftAlone()
    {
        CreateZip(WholeRelease());
        WriteFile(Path.Combine(ApiUpdateDirectory, "swap-journal.txt"), "swapping");
        WriteFile(Path.Combine(ApiUpdateDirectory, "Previous", "Api", "appsettings.json"), "the user's settings");

        ReleaseUnpackResult result = new ReleaseZipUnpacker(NoLimit).Unpack(ZipPath, ReleaseDirectory, LaunchedProgram.ModServer);

        Assert.Equal(ReleaseUnpackResult.SwapNotFinished, result);
        Assert.Equal([Path.Combine("Previous", "Api", "appsettings.json"), "swap-journal.txt"], FilesIn(ApiUpdateDirectory));
    }

    [Fact]
    public void AFileThatIsNotAZipIsRefusedAsDamaged()
    {
        WriteFile(ZipPath, "not a zip");

        ReleaseUnpackResult result = new ReleaseZipUnpacker(NoLimit).Unpack(ZipPath, ReleaseDirectory, LaunchedProgram.ModServer);

        Assert.Equal(ReleaseUnpackResult.Damaged, result);
        Assert.False(Directory.Exists(ApiUpdateDirectory));
    }

    // A file another program holds in an earlier update's directory cannot be replaced; the update stops instead of mixing two updates.
    [Fact]
    public void AnEarlierUpdateThatCannotBeDeletedStopsTheUnpacking()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows refuses to delete a file that is open.");
        CreateZip(WholeRelease());
        string heldPath = Path.Combine(ApiUpdateDirectory, "Api", "AzurLaneModManager.Api.Tray.exe");
        WriteFile(heldPath, "held by the virus scanner");
        using FileStream held = new FileStream(heldPath, FileMode.Open, FileAccess.Read, FileShare.None);

        Assert.Throws<IOException>(() => new ReleaseZipUnpacker(NoLimit).Unpack(ZipPath, ReleaseDirectory, LaunchedProgram.ModServer));
    }

    public void Dispose() =>
        _directory.Dispose();

    [Fact]
    public void DiscardingDeletesWhatWasUnpacked()
    {
        CreateZip(WholeRelease());
        ReleaseZipUnpacker unpacker = new ReleaseZipUnpacker(NoLimit);
        unpacker.Unpack(ZipPath, ReleaseDirectory, LaunchedProgram.DesktopApp);

        unpacker.Discard(ReleaseDirectory, LaunchedProgram.DesktopApp);

        Assert.False(Directory.Exists(DesktopUpdateDirectory));
    }

    [Fact]
    public void DiscardingTheOnlyUnpackedPartLeavesNoUpdateDirectory()
    {
        CreateZip(WholeRelease());
        ReleaseZipUnpacker unpacker = new ReleaseZipUnpacker(NoLimit);
        unpacker.Unpack(ZipPath, ReleaseDirectory, LaunchedProgram.DesktopApp);

        unpacker.Discard(ReleaseDirectory, LaunchedProgram.DesktopApp);

        Assert.False(Directory.Exists(Path.Combine(ReleaseDirectory, "Update")));
    }

    [Fact]
    public void ARefusedZipLeavesNoUpdateDirectory()
    {
        CreateZip([.. WholeRelease(), "AzurLaneModManager/Api/not\0a-path.txt"]);

        new ReleaseZipUnpacker(NoLimit).Unpack(ZipPath, ReleaseDirectory, LaunchedProgram.ModServer);

        Assert.False(Directory.Exists(Path.Combine(ReleaseDirectory, "Update")));
    }

    [Fact]
    public void DiscardingLeavesTheOtherProgramsPartAlone()
    {
        CreateZip(WholeRelease());
        ReleaseZipUnpacker unpacker = new ReleaseZipUnpacker(NoLimit);
        unpacker.Unpack(ZipPath, ReleaseDirectory, LaunchedProgram.ModServer);

        unpacker.Discard(ReleaseDirectory, LaunchedProgram.DesktopApp);

        Assert.Equal(ApiPartFiles, FilesIn(ApiUpdateDirectory));
    }

    [Fact]
    public void DiscardingLeavesASwapThatIsNotFinishedAlone()
    {
        string journalPath = Path.Combine(DesktopUpdateDirectory, ReleaseLayout.SwapJournalFileName);
        WriteFile(journalPath, string.Empty);

        new ReleaseZipUnpacker(NoLimit).Discard(ReleaseDirectory, LaunchedProgram.DesktopApp);

        Assert.True(File.Exists(journalPath));
    }

    [Fact]
    public void DiscardingWithNothingUnpackedDoesNothing()
    {
        new ReleaseZipUnpacker(NoLimit).Discard(ReleaseDirectory, LaunchedProgram.DesktopApp);

        Assert.False(Directory.Exists(DesktopUpdateDirectory));
    }

    private static IEnumerable<string> WholeRelease() =>
    [
        DesktopLauncherEntry,
        ApiLauncherEntry,
        DesktopAppEntry,
        DesktopAppLibraryEntry,
        TrayProgramEntry,
        TrayProgramSettingsEntry,
        TrayProgramLibraryEntry,
        ReadMeEntry
    ];

    private static void WriteFile(string path, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    // Each entry holds its own name, so its size is the length of its name.
    private void CreateZip(IEnumerable<string> entryNames)
    {
        using ZipArchive zip = ZipFile.Open(ZipPath, ZipArchiveMode.Create);
        foreach (string entryName in entryNames)
        {
            using Stream entry = zip.CreateEntry(entryName).Open();
            entry.Write(Encoding.UTF8.GetBytes(entryName));
        }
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
}
