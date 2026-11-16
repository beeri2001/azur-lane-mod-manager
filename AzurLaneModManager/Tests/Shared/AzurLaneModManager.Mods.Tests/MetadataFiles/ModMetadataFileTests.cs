using System.Security.Cryptography;
using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods.MetadataFiles;
using AzurLaneModManager.Mods.Previews;
using AzurLaneModManager.Mods.Tests.Support;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Mods.Tests.MetadataFiles;

public sealed class ModMetadataFileTests
{
    private const string LivePath = "AssetBundles/live2d/beierfasite_2";
    private const string PaintingPath = "AssetBundles/painting/beierfasite_2_tex";

    private readonly ModDirectoryLayout _modDirectoryLayout = new ModDirectoryLayout();
    private readonly ModMetadataFileWriter _writer = new ModMetadataFileWriter();
    private readonly ModMetadataFileReaderSpy _reader = new ModMetadataFileReaderSpy(new ModDirectoryLayout());

    [Fact]
    public async Task AWrittenFileIsReadBackWithEverythingItHolds()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        Mod mod = WriteMod(directory.Path);
        ModMetadataFile written = ModMetadataFile.Factory.ForMod(mod, "preview.png");
        File.WriteAllBytes(Path.Combine(directory.Path, "preview.png"), [9]);
        await _writer.WriteAsync(directory.Path, written, TestContext.Current.CancellationToken);

        ModMetadataFileReading reading = _reader.Read(directory.Path, TestContext.Current.CancellationToken);

        Assert.True(_reader.HasMetadataFile(directory.Path));
        Assert.True(reading.IsValid);
        ModMetadataFile file = reading.File!;
        Assert.Equal(ModMetadataFile.CurrentFormatVersion, file.FormatVersion);
        Assert.Equal(("Belfast · Maid", "In her maid outfit.", "https://example.org/belfast"), (file.Name, file.Description, file.Source));
        Assert.Equal((ModConstants.Categories.Skin, ModConstants.SkinSubCategories.Live2D), (file.Category, file.SubCategory));
        Assert.Equal([TestShips.Belfast], file.ShipOrCharacterIds);
        Assert.Equal(["Someone", "Someone else"], file.Authors);
        Assert.Equal([LivePath, PaintingPath], file.Files.Select(entry => entry.TargetPath));
        Assert.Equal(mod.Files.Single(modFile => modFile.TargetPath == LivePath).ContentHash, file.Files[0].ContentHash);
        Assert.Equal("preview.png", file.Preview);
        Assert.Equal((0.3, 0.6, 2.0, 1.5), (file.PreviewPlacement.CardCenterX, file.PreviewPlacement.CardCenterY, file.PreviewPlacement.CardZoom, file.PreviewPlacement.DetailsZoom));
    }

    [Fact]
    public void ADirectoryWithoutTheFileIsNoModOfOurFormat()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();

        Assert.False(_reader.HasMetadataFile(directory.Path));
    }

    [Fact]
    public async Task AChangedFileACutFileAndAMissingFileAreNamed()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        Mod mod = WriteMod(directory.Path);
        mod.Files.Add(CreateFile("AssetBundles/paintingface/beierfasite_2", [1, 2]));
        await _writer.WriteAsync(directory.Path, ModMetadataFile.Factory.ForMod(mod, null), TestContext.Current.CancellationToken);
        // The same size with other bytes, and a shorter file.
        File.WriteAllBytes(Path.Combine(directory.Path, _modDirectoryLayout.GetRelativeFilePath(LivePath)), [7, 7]);
        File.WriteAllBytes(Path.Combine(directory.Path, _modDirectoryLayout.GetRelativeFilePath(PaintingPath)), [4]);

        ModMetadataFileReading reading = _reader.Read(directory.Path, TestContext.Current.CancellationToken);

        IEnumerable<(ModMetadataFileProblem, string)> query =
            from issue in reading.Issues
            orderby issue.Path
            select (issue.Problem, issue.Path!);

        List<(ModMetadataFileProblem, string)> issues = query.ToList();

        Assert.False(reading.IsValid);
        Assert.Equal(
            [(ModMetadataFileProblem.FileHashWrong, LivePath), (ModMetadataFileProblem.FileSizeWrong, PaintingPath), (ModMetadataFileProblem.FileMissing, "AssetBundles/paintingface/beierfasite_2")],
            issues);
    }

    [Fact]
    public async Task AMissingPreviewAndAPreviewOutsideTheDirectoryAreNamed()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        Mod mod = WriteMod(directory.Path);
        await _writer.WriteAsync(directory.Path, ModMetadataFile.Factory.ForMod(mod, "preview.png"), TestContext.Current.CancellationToken);
        ModMetadataFileReading missing = _reader.Read(directory.Path, TestContext.Current.CancellationToken);
        await _writer.WriteAsync(directory.Path, ModMetadataFile.Factory.ForMod(mod, "../preview.png"), TestContext.Current.CancellationToken);

        ModMetadataFileReading outside = _reader.Read(directory.Path, TestContext.Current.CancellationToken);

        Assert.Equal(ModMetadataFileProblem.PreviewMissing, Assert.Single(missing.Issues).Problem);
        Assert.Equal(ModMetadataFileProblem.PreviewNameInvalid, Assert.Single(outside.Issues).Problem);
    }

    [Fact]
    public async Task APathThatIsNoGamePathAndAPathListedTwiceAreNamed()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        Mod mod = WriteMod(directory.Path);
        ModMetadataFile file = ModMetadataFile.Factory.ForMod(mod, null);
        file.Files.Add(new ModMetadataFileEntry { TargetPath = "AssetBundles/../../outside", ContentHash = "00", ContentLength = 1 });
        file.Files.Add(new ModMetadataFileEntry { TargetPath = "live2d/bad\u0000name", ContentHash = "00", ContentLength = 1 });
        file.Files.Add(new ModMetadataFileEntry { TargetPath = "live2d\\BEIERFASITE_2", ContentHash = "00", ContentLength = 1 });
        await _writer.WriteAsync(directory.Path, file, TestContext.Current.CancellationToken);

        ModMetadataFileReading reading = _reader.Read(directory.Path, TestContext.Current.CancellationToken);

        IEnumerable<ModMetadataFileProblem> query =
            from issue in reading.Issues
            orderby issue.Problem
            select issue.Problem;

        List<ModMetadataFileProblem> problems = query.ToList();

        Assert.Equal([ModMetadataFileProblem.PathInvalid, ModMetadataFileProblem.PathInvalid, ModMetadataFileProblem.PathListedTwice], problems);
    }

    [Fact]
    public async Task GamePathsAndHashesComeBackAsTheCatalogWritesThem()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        Mod mod = WriteMod(directory.Path);
        ModMetadataFile file = ModMetadataFile.Factory.ForMod(mod, null);
        file.Files[0].TargetPath = "live2d\\beierfasite_2";
        file.Files[0].ContentHash = file.Files[0].ContentHash.ToUpperInvariant();
        await _writer.WriteAsync(directory.Path, file, TestContext.Current.CancellationToken);

        ModMetadataFileReading reading = _reader.Read(directory.Path, TestContext.Current.CancellationToken);

        Assert.True(reading.IsValid);
        Assert.Equal(LivePath, reading.File!.Files[0].TargetPath);
        Assert.Equal(mod.Files.Single(modFile => modFile.TargetPath == LivePath).ContentHash, reading.File.Files[0].ContentHash);
    }

    [Fact]
    public async Task TextIsWrittenAsItIsForAPersonToRead()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        Mod mod = WriteMod(directory.Path);
        mod.Name = "Belfast · メイド";

        await _writer.WriteAsync(directory.Path, ModMetadataFile.Factory.ForMod(mod, null), TestContext.Current.CancellationToken);
        string text = File.ReadAllText(Path.Combine(directory.Path, ModMetadataFile.FileName));

        Assert.Contains("\"name\": \"Belfast · メイド\"", text);
    }

    [Fact]
    public async Task AFileWithoutGameFilesOrWithAPlacementOutOfLimitsIsNotValid()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        ModMetadataFile file = new ModMetadataFile { Name = "Empty", Category = ModConstants.Categories.LoadingScreen, PreviewPlacement = new ModPreviewPlacement { CardZoom = ModPreviewPlacement.MaximumZoom + 1 } };
        await _writer.WriteAsync(directory.Path, file, TestContext.Current.CancellationToken);

        ModMetadataFileReading reading = _reader.Read(directory.Path, TestContext.Current.CancellationToken);

        Assert.Equal([ModMetadataFileProblem.PlacementOutOfLimits, ModMetadataFileProblem.NoFiles], reading.Issues.Select(issue => issue.Problem));
    }

    [Theory]
    [InlineData("{ \"formatVersion\": 2, \"name\": \"Later\" }", ModMetadataFileProblem.VersionUnknown)]
    [InlineData("{ \"name\": \"No version\" }", ModMetadataFileProblem.Unreadable)]
    [InlineData("not json", ModMetadataFileProblem.Unreadable)]
    [InlineData("[1, 2]", ModMetadataFileProblem.Unreadable)]
    [InlineData("{ \"FormatVersion\": 1 }", ModMetadataFileProblem.Unreadable)]
    public void AFileOfAnotherVersionOrNotOursIsNotRead(string content, ModMetadataFileProblem problem)
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        File.WriteAllText(Path.Combine(directory.Path, ModMetadataFile.FileName), content);

        ModMetadataFileReading reading = _reader.Read(directory.Path, TestContext.Current.CancellationToken);

        Assert.Null(reading.File);
        Assert.Equal(problem, Assert.Single(reading.Issues).Problem);
    }

    [Fact]
    public void NullsInTheFileAreReadAsEmpty()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        File.WriteAllText(Path.Combine(directory.Path, ModMetadataFile.FileName), "{ \"formatVersion\": 1, \"name\": null, \"tags\": null, \"authors\": [\"Someone\", null], \"files\": [null], \"previewPlacement\": null }");

        ModMetadataFileReading reading = _reader.Read(directory.Path, TestContext.Current.CancellationToken);

        Assert.NotNull(reading.File);
        Assert.Equal(string.Empty, reading.File.Name);
        Assert.Equal(["Someone"], reading.File.Authors);
        Assert.Equal(ModMetadataFileProblem.PathInvalid, Assert.Single(reading.Issues).Problem);
    }

    // A file exported while mods had tags still lists them (user, 2026-11-14: tags are gone); the rest of it reads as before.
    [Fact]
    public void TheTagsOfAFileExportedWhileModsHadThemAreLeftOut()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        File.WriteAllText(Path.Combine(directory.Path, ModMetadataFile.FileName), "{ \"formatVersion\": 1, \"name\": \"Belfast · Maid\", \"tags\": [\"royal navy\"], \"authors\": [\"Someone\"] }");

        ModMetadataFileReading reading = _reader.Read(directory.Path, TestContext.Current.CancellationToken);

        Assert.NotNull(reading.File);
        Assert.Equal("Belfast · Maid", reading.File.Name);
        Assert.Equal(["Someone"], reading.File.Authors);
    }

    [Fact]
    public async Task TheUnusedFilesAreListedAndReadBack()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        Mod mod = WriteMod(directory.Path);
        mod.UnusedFiles =
        [
            new ModUnusedFile { Id = Guid.NewGuid(), Path = "p.png", ContentHash = "BB", ContentLength = 3 },
            new ModUnusedFile { Id = Guid.NewGuid(), Path = "notes/readme.txt", ContentHash = "aa", ContentLength = 12 }
        ];
        await _writer.WriteAsync(directory.Path, ModMetadataFile.Factory.ForMod(mod, null), TestContext.Current.CancellationToken);

        ModMetadataFileReading reading = _reader.Read(directory.Path, TestContext.Current.CancellationToken);

        Assert.True(reading.IsValid);
        List<ModMetadataFileUnusedEntry> unusedFiles = reading.File!.UnusedFiles;
        Assert.Equal(["notes/readme.txt", "p.png"], unusedFiles.Select(entry => entry.Path));
        Assert.Equal(("aa", 12L), (unusedFiles[0].ContentHash, unusedFiles[0].ContentLength));
        Assert.Equal("bb", unusedFiles[1].ContentHash);
    }

    [Fact]
    public void AFileWithoutUnusedFilesListsNone()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        File.WriteAllText(Path.Combine(directory.Path, ModMetadataFile.FileName), "{ \"formatVersion\": 1, \"files\": [], \"unusedFiles\": null }");

        ModMetadataFileReading reading = _reader.Read(directory.Path, TestContext.Current.CancellationToken);

        Assert.NotNull(reading.File);
        Assert.Empty(reading.File.UnusedFiles);
    }

    [Fact]
    public async Task AnUnusedPathThatLeavesTheDirectoryAndOneListedTwiceAreNamed()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        Mod mod = WriteMod(directory.Path);
        ModMetadataFile file = ModMetadataFile.Factory.ForMod(mod, null);
        file.UnusedFiles.Add(new ModMetadataFileUnusedEntry { Path = "notes\\readme.txt", ContentHash = "aa", ContentLength = 1 });
        file.UnusedFiles.Add(new ModMetadataFileUnusedEntry { Path = "../outside.txt", ContentHash = "aa", ContentLength = 1 });
        file.UnusedFiles.Add(new ModMetadataFileUnusedEntry { Path = "NOTES/README.TXT", ContentHash = "aa", ContentLength = 1 });
        await _writer.WriteAsync(directory.Path, file, TestContext.Current.CancellationToken);

        ModMetadataFileReading reading = _reader.Read(directory.Path, TestContext.Current.CancellationToken);

        IEnumerable<(ModMetadataFileProblem, string?)> query =
            from issue in reading.Issues
            orderby issue.Problem
            select (issue.Problem, issue.Path);

        List<(ModMetadataFileProblem, string?)> issues = query.ToList();

        Assert.Equal([(ModMetadataFileProblem.UnusedPathInvalid, "../outside.txt"), (ModMetadataFileProblem.UnusedPathListedTwice, "NOTES/README.TXT")], issues);
        Assert.Equal("notes/readme.txt", reading.File!.UnusedFiles[0].Path);
    }

    [Theory]
    [InlineData("null", new int[0])]
    [InlineData("[30311, 20212, 30311]", new[] { 30311, 20212 })]
    public void ShipsAreReadOnceEachAndANullAsNone(string shipIds, int[] expectedShipIds)
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        File.WriteAllText(Path.Combine(directory.Path, ModMetadataFile.FileName), $"{{ \"formatVersion\": 1, \"name\": \"Takao\", \"shipOrCharacterIds\": {shipIds} }}");

        ModMetadataFileReading reading = _reader.Read(directory.Path, TestContext.Current.CancellationToken);

        Assert.NotNull(reading.File);
        Assert.Equal(expectedShipIds, reading.File.ShipOrCharacterIds);
    }

    // A mod with two game files, written into the directory at their places.
    private Mod WriteMod(string directory)
    {
        Mod mod = new Mod
        {
            Id = Guid.NewGuid(),
            Name = "Belfast · Maid",
            Description = "In her maid outfit.",
            Authors = ["Someone", "Someone else"],
            Source = "https://example.org/belfast",
            Category = ModConstants.Categories.Skin,
            SubCategory = ModConstants.SkinSubCategories.Live2D,
            ShipOrCharacterIds = [TestShips.Belfast],
            PreviewPlacement = new ModPreviewPlacement { CardCenterX = 0.3, CardCenterY = 0.6, CardZoom = 2, DetailsZoom = 1.5 },
            Files = [CreateFile(PaintingPath, [1, 2, 3]), CreateFile(LivePath, [4, 5])]
        };

        WriteFile(directory, PaintingPath, [1, 2, 3]);
        WriteFile(directory, LivePath, [4, 5]);

        return mod;
    }

    private static ModFile CreateFile(string targetPath, byte[] content) =>
        new ModFile { Id = Guid.NewGuid(), TargetPath = targetPath, ContentHash = Convert.ToHexStringLower(SHA256.HashData(content)), ContentLength = content.Length };

    private void WriteFile(string directory, string targetPath, byte[] content)
    {
        string path = Path.Combine(directory, _modDirectoryLayout.GetRelativeFilePath(targetPath));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, content);
    }
}
