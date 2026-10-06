using AzurLaneModManager.Core.Mods;
using AzurLaneModManager.MobileApp.ModInstall;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Tests.ModInstall;

public sealed class LocalModStorageServiceTests
{
    [Fact]
    public void KeepsAModInItsOwnDirectoryWithItsFilesAtTheirGamePaths()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        LocalModStorageService storage = new LocalModStorageService(directory.Path);
        Mod mod = BuildMod("Mod", "AssetBundles/painting/test_1", 3);

        string modDirectory = storage.GetModDirectory(mod);
        string filePath = storage.GetFilePath(mod, mod.Files[0]);

        Assert.Equal(Path.Combine(directory.Path, ModFolderLayout.GetFolderName(mod.Id, mod.Name)), modDirectory);
        Assert.Equal(Path.GetFullPath(Path.Combine(modDirectory, "painting", "test_1")), Path.GetFullPath(filePath));
    }

    [Fact]
    public void RefusesAFilePathThatLeavesTheModsDirectory()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        LocalModStorageService storage = new LocalModStorageService(directory.Path);
        Mod mod = BuildMod("Mod", "AssetBundles/../../outside", 3);

        Assert.Throws<InvalidDataException>(() => storage.GetFilePath(mod, mod.Files[0]));
        Assert.False(storage.IsFullyPresent(mod));
    }

    [Fact]
    public void AModIsFullyPresentOnlyWhenEveryFileHasItsFullSize()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        LocalModStorageService storage = new LocalModStorageService(directory.Path);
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
        LocalModStorageService storage = new LocalModStorageService(directory.Path);
        Mod mod = BuildMod("Mod", "AssetBundles/painting/test_1", 3);
        Directory.CreateDirectory(storage.GetModDirectory(mod));
        File.WriteAllBytes(Path.Combine(storage.GetModDirectory(mod), "preview.png"), [1]);

        storage.StampPreview(mod);
        string? stamped = storage.FindPreview(mod);
        storage.StampPreview(mod);
        string? stampedAgain = storage.FindPreview(mod);

        Assert.NotNull(stamped);
        Assert.Matches(@"^preview\.\d+\.png$", Path.GetFileName(stamped));
        Assert.Equal(stamped, stampedAgain);
    }

    [Fact]
    public void FindsNoPreviewForAModWithoutOne()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        LocalModStorageService storage = new LocalModStorageService(directory.Path);
        Mod mod = BuildMod("Mod", "AssetBundles/painting/test_1", 3);

        storage.StampPreview(mod);

        Assert.Null(storage.FindPreview(mod));
    }

    [Fact]
    public void DeletesAModsDirectoryAndIgnoresOneThatIsNotThere()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        LocalModStorageService storage = new LocalModStorageService(directory.Path);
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
