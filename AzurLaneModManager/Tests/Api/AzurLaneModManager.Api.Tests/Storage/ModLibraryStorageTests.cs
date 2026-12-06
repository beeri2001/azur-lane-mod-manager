using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Edits;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Api.Tests.Storage;

public sealed class ModLibraryStorageTests
{
    private const string KeptPath = "AssetBundles/live2d/kept";
    private const string ReplacedPath = "AssetBundles/live2d/replaced";
    private const string RemovedPath = "AssetBundles/live2d/removed";
    private const string AddedPath = "AssetBundles/live2d/added";

    [Fact]
    public async Task ARevertedEditLeavesEverythingAsItWasAndCanBeAppliedAgain()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        ModLibraryStorage storage = new ModLibraryStorage(
            new StorageLocations(
                Path.Combine(directory.Path, "mod-catalog.db"),
                Path.Combine(directory.Path, "Library"),
                Path.Combine(directory.Path, "ship-catalog.db"),
                Path.Combine(directory.Path, "character-catalog.db"),
                Path.Combine(directory.Path, "Updates"),
                Path.Combine(directory.Path, "GameFileImport")),
            new ModDirectoryLayout());
        Mod mod = new Mod { Id = Guid.NewGuid(), Name = "Reverted edit" };
        await storage.SaveFileAsync(mod, KeptPath, new MemoryStream([1]), cancellationToken);
        await storage.SaveFileAsync(mod, ReplacedPath, new MemoryStream([2]), cancellationToken);
        await storage.SaveFileAsync(mod, RemovedPath, new MemoryStream([3]), cancellationToken);
        await storage.SavePreviewAsync(mod, new MemoryStream(TestMod.PngImage), cancellationToken);
        await storage.SaveEditFileAsync(mod, ReplacedPath, new MemoryStream([4]), cancellationToken);
        await storage.SaveEditFileAsync(mod, AddedPath, new MemoryStream([5]), cancellationToken);
        await storage.SaveEditPreviewAsync(mod, new MemoryStream(TestMod.JpegImage), cancellationToken);
        string modDirectory = storage.GetModDirectory(mod);
        List<string> filesBefore = DescribeFiles(modDirectory);

        AppliedModEdit revertedEdit = Apply();
        storage.RevertEdit(revertedEdit);
        List<string> filesAfterRevert = DescribeFiles(modDirectory);
        AppliedModEdit appliedEdit = Apply();
        storage.FinishEdit(appliedEdit);

        // The files stored for the edit are back where they were too, so applying it again works.
        Assert.Equal(filesBefore, filesAfterRevert);
        Assert.False(Directory.Exists(modDirectory));
        List<string> expectedFiles =
        [
            "live2d/added: 05",
            "live2d/kept: 01",
            "live2d/replaced: 04",
            $"preview.jpg: {Convert.ToHexString(TestMod.JpegImage)}"
        ];
        Assert.Equal(expectedFiles, DescribeFiles(storage.GetModDirectory(new Mod { Id = mod.Id, Name = "Renamed edit" })));

        AppliedModEdit Apply() =>
            storage.ApplyEdit(mod, "Renamed edit", [ReplacedPath, AddedPath], [RemovedPath], [], [], ModPreviewChange.Replace, ModPreviewChange.Keep);
    }

    // Every file in the directory with its content, so two states of it can be compared.
    private static List<string> DescribeFiles(string directory)
    {
        IEnumerable<string> query =
            from filePath in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)
            let relativePath = Path.GetRelativePath(directory, filePath).Replace('\\', '/')
            orderby relativePath
            select $"{relativePath}: {Convert.ToHexString(File.ReadAllBytes(filePath))}";

        return query.ToList();
    }
}
