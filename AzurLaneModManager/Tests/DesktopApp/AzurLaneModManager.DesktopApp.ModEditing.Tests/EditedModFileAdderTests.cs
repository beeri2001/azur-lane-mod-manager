using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Bundles.Identity;
using AzurLaneModManager.DesktopApp.ModEditing.Details;
using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Classification;
using AzurLaneModManager.Tests.Support.Bundles;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;
using AzurLaneModManager.Tests.Support;
using AzurLaneModManager.ShipsAndCharacters;

namespace AzurLaneModManager.DesktopApp.ModEditing.Tests;

public sealed class EditedModFileAdderTests
{
    private readonly EditedModFileAdder _adder = new EditedModFileAdder(
        new AddedFileFinder(),
        new UnityBundleIdentityReader(new UnityBundleSignatureChecker()),
        new ModCategoryClassifier(),
        CreateFinder(TestShipsAndCharacters.CreateService()),
        new SkinAnimationClassifier());

    // The bundle says which of the mod's files it is, whatever it is called.
    [Fact]
    public void ABundleReplacesTheFileWithTheGamePathItNames()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string path = new TestBundleWriter { GamePath = "painting/beierfasite_2_tex" }
            .Write(Path.Combine(directory.Path, "new_painting"));
        Mod mod = CreateMod([TestShips.Belfast], ModConstants.SkinSubCategories.Live2D,
            "AssetBundles/live2d/beierfasite_2", "AssetBundles/painting/beierfasite_2_tex");
        EditedModDetails details = new EditedModDetails(mod);

        bool found = _adder.AddFiles(details, _adder.ReadFiles([path]));

        EditedModFile file = Assert.Single(details.Files,
            file => file.TargetPath == "AssetBundles/painting/beierfasite_2_tex");
        Assert.Equal(2, details.Files.Count);
        Assert.True(file.IsReplaced);
        Assert.True(file.IsNamedOtherwise);
        Assert.Equal(path, file.SourcePath);
        Assert.False(found);
    }

    [Fact]
    public void AFileThatIsNoBundleOrADamagedBundleIsListedWithWhatIsWrong()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string textPath = Path.Combine(directory.Path, "readme.txt");
        File.WriteAllText(textPath, "Not a bundle.");
        string damagedPath = new TestBundleWriter { GamePath = "painting/beierfasite_2" }
            .Write(Path.Combine(directory.Path, "beierfasite_2"));
        byte[] content = File.ReadAllBytes(damagedPath);
        File.WriteAllBytes(damagedPath, content[..(content.Length * 2 / 3)]);
        Mod mod = CreateMod([TestShips.Belfast], ModConstants.SkinSubCategories.Live2D, "AssetBundles/live2d/beierfasite_2");
        EditedModDetails details = new EditedModDetails(mod);

        _adder.AddFiles(details, _adder.ReadFiles([textPath, damagedPath]));

        IEnumerable<EditedModFileProblem?> problemQuery =
            from file in details.Files
            where file.IsAdded
            select file.Problem;

        List<EditedModFileProblem?> problems = problemQuery.ToList();

        Assert.Equal([EditedModFileProblem.NotBundle, EditedModFileProblem.Damaged], problems);
        Assert.Equal([ModFilesProblem.UnusableFiles], details.FindFileProblems());
    }

    // As the importer finds it: from the painting the bundle names.
    [Fact]
    public void ASkinWithoutAShipGetsTheOneItsAddedBundlesName()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string path = new TestBundleWriter { GamePath = "painting/aidang_4" }
            .Write(Path.Combine(directory.Path, "aidang_4"));
        EditedModDetails details = new EditedModDetails(CreateMod([], ModConstants.SkinSubCategories.Static));

        bool found = _adder.AddFiles(details, _adder.ReadFiles([path]));

        Assert.True(found);
        Assert.Equal([TestShips.Atago], details.ShipOrCharacterIds);
    }

    [Fact]
    public void ASkinIsAnimatedAsTheFilesItWillHaveSay()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string path = new TestBundleWriter { GamePath = "spinepainting/beierfasite_2" }
            .Write(Path.Combine(directory.Path, "beierfasite_2"));
        Mod mod = CreateMod([TestShips.Belfast], ModConstants.SkinSubCategories.Static,
            "AssetBundles/painting/beierfasite_2_tex");
        EditedModDetails details = new EditedModDetails(mod);

        _adder.AddFiles(details, _adder.ReadFiles([path]));

        Assert.Equal(ModConstants.SkinSubCategories.Dynamic, details.SubCategory);
    }

    [Fact]
    public void OnlyFilesBecomeUnusedFiles()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string filePath = Path.Combine(directory.Path, "notes.txt");
        File.WriteAllText(filePath, "Notes.");
        string directoryPath = Path.Combine(directory.Path, "extras");
        Directory.CreateDirectory(directoryPath);
        Mod mod = CreateMod([TestShips.Belfast], ModConstants.SkinSubCategories.Static,
            "AssetBundles/painting/beierfasite_2_tex");
        EditedModDetails details = new EditedModDetails(mod);
        string missingPath = Path.Combine(directory.Path, "missing");

        IReadOnlyList<string> files = _adder.FindUnusedFiles([filePath, directoryPath, missingPath]);
        _adder.AddUnusedFiles(details, files);

        Assert.Equal([filePath], files);
        EditedUnusedFile file = Assert.Single(details.UnusedFiles);
        Assert.Equal("notes.txt", file.Path);
        Assert.Equal(filePath, file.SourcePath);
    }

    private static Mod CreateMod(List<int> shipIds, string subCategory, params string[] targetPaths)
    {
        IEnumerable<ModFile> fileQuery =
            from targetPath in targetPaths
            select new ModFile { Id = Guid.NewGuid(), TargetPath = targetPath };

        return new Mod
        {
            Id = Guid.NewGuid(),
            Name = "Belfast · Maid",
            Authors = ["Someone"],
            Category = ModConstants.Categories.Skin,
            SubCategory = subCategory,
            ShipOrCharacterIds = shipIds,
            Files = fileQuery.ToList()
        };
    }

    private static ShipOrCharacterFinder CreateFinder(ShipAndCharacterService shipAndCharacterService) =>
        new ShipOrCharacterFinder(new PaintingGroupFinder(new BundleNameParser(), shipAndCharacterService), shipAndCharacterService);
}
