using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.MobileApp.ModInstall.Tests;

public sealed class LocalModStorageTests
{
    private readonly ModDirectoryLayout _modDirectoryLayout = new ModDirectoryLayout();

    [Fact]
    public void KeepsAModInItsOwnDirectoryWithItsFilesAtTheirGamePaths()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        LocalModStorage storage = new LocalModStorage(directory.Path, _modDirectoryLayout);
        Mod mod = BuildMod("Mod", "AssetBundles/painting/test_1", 3);

        string modDirectory = storage.GetModDirectory(mod);
        string filePath = storage.GetFilePath(mod, mod.Files[0]);

        Assert.Equal(Path.Combine(directory.Path, _modDirectoryLayout.GetDirectoryName(mod.Id, mod.Name)), modDirectory);
        Assert.Equal(Path.GetFullPath(Path.Combine(modDirectory, "painting", "test_1")), Path.GetFullPath(filePath));
    }

    [Fact]
    public void RefusesAFilePathThatLeavesTheModsDirectory()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        LocalModStorage storage = new LocalModStorage(directory.Path, _modDirectoryLayout);
        Mod mod = BuildMod("Mod", "AssetBundles/../../outside", 3);

        Assert.Throws<InvalidDataException>(() => storage.GetFilePath(mod, mod.Files[0]));
        Assert.False(storage.IsFullyPresent(mod));
    }

    [Fact]
    public void AModIsFullyPresentOnlyWhenEveryFileHasItsFullSize()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        LocalModStorage storage = new LocalModStorage(directory.Path, _modDirectoryLayout);
        Mod mod = BuildMod("Mod", "AssetBundles/painting/test_1", 3);
        string filePath = storage.GetFilePath(mod, mod.Files[0]);

        bool presentWithoutFile = storage.IsFullyPresent(mod);
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        File.WriteAllBytes(filePath, [1, 2]);
        bool presentWithShortFile = storage.IsFullyPresent(mod);
        File.WriteAllBytes(filePath, [1, 2, 3]);
        bool presentWithFullFile = storage.IsFullyPresent(mod);

        Assert.False(presentWithoutFile);
        Assert.False(presentWithShortFile);
        Assert.True(presentWithFullFile);
    }

    [Fact]
    public void StampsADownloadedPreviewOnceSoAReplacedPreviewGetsANewPath()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        LocalModStorage storage = new LocalModStorage(directory.Path, _modDirectoryLayout);
        Mod mod = BuildMod("Mod", "AssetBundles/painting/test_1", 3);
        Directory.CreateDirectory(storage.GetModDirectory(mod));
        File.WriteAllBytes(Path.Combine(storage.GetModDirectory(mod), "preview.png"), [1]);

        storage.StampImages(mod);
        string? stamped = storage.FindPreview(mod);
        storage.StampImages(mod);
        string? stampedAgain = storage.FindPreview(mod);

        Assert.NotNull(stamped);
        Assert.Matches(@"^preview\.\d+\.png$", Path.GetFileName(stamped));
        Assert.Equal(stamped, stampedAgain);
    }

    [Fact]
    public void StampsADownloadedCardImageApartFromThePreview()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        LocalModStorage storage = new LocalModStorage(directory.Path, _modDirectoryLayout);
        Mod mod = BuildMod("Mod", "AssetBundles/painting/test_1", 3);
        Directory.CreateDirectory(storage.GetModDirectory(mod));
        File.WriteAllBytes(Path.Combine(storage.GetModDirectory(mod), "preview.png"), [1]);
        File.WriteAllBytes(Path.Combine(storage.GetModDirectory(mod), "card.jpg"), [2]);

        storage.StampImages(mod);
        string? cardImage = storage.FindCardImage(mod);
        string? preview = storage.FindPreview(mod);

        Assert.NotNull(cardImage);
        Assert.Matches(@"^card\.\d+\.jpg$", Path.GetFileName(cardImage));
        Assert.Equal([2], File.ReadAllBytes(cardImage));
        Assert.Matches(@"^preview\.\d+\.png$", Path.GetFileName(preview!));
    }

    [Fact]
    public void FindsNoPreviewForAModWithoutOne()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        LocalModStorage storage = new LocalModStorage(directory.Path, _modDirectoryLayout);
        Mod mod = BuildMod("Mod", "AssetBundles/painting/test_1", 3);

        storage.StampImages(mod);

        Assert.Null(storage.FindPreview(mod));
        Assert.Null(storage.FindCardImage(mod));
    }

    [Fact]
    public void DeletesAModsDirectoryAndIgnoresOneThatIsNotThere()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        LocalModStorage storage = new LocalModStorage(directory.Path, _modDirectoryLayout);
        Mod mod = BuildMod("Mod", "AssetBundles/painting/test_1", 3);
        string filePath = storage.GetFilePath(mod, mod.Files[0]);
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        File.WriteAllBytes(filePath, [1, 2, 3]);

        storage.DeleteModDirectory(mod);
        storage.DeleteModDirectory(mod);

        Assert.False(Directory.Exists(storage.GetModDirectory(mod)));
    }

    private static Mod BuildMod(string name, string targetPath, long length)
    {
        Guid modId = Guid.NewGuid();

        return new Mod
        {
            Id = modId,
            Name = name,
            Files = [new ModFile { Id = Guid.NewGuid(), ModId = modId, TargetPath = targetPath, ContentHash = "hash", ContentLength = length }]
        };
    }
}
