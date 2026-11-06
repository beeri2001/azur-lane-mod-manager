using AzurLaneModManager.DesktopApp.ModEditing.Details;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.DesktopApp.ModEditing.Tests;

public sealed class AddedFileFinderTests
{
    [Fact]
    public void ADirectoryGivesTheFilesInItsGameDirectoriesAndAFileItself()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string modDirectory = Path.Combine(directory.Path, "Belfast Maid");
        string live2dFile = CreateFile(modDirectory, "live2d", "beierfasite_2");
        string paintingFile = CreateFile(modDirectory, Path.Combine("v2", "Painting"), "beierfasite_2_tex");
        CreateFile(modDirectory, string.Empty, "preview.png");
        CreateFile(modDirectory, "notes", "readme.txt");
        string looseFile = CreateFile(directory.Path, "Downloads", "loose_bundle");

        IReadOnlyList<string> files = new AddedFileFinder().FindFiles([modDirectory, looseFile, Path.Combine(directory.Path, "missing")]);

        Assert.Equal([live2dFile, paintingFile, looseFile], files);
    }

    private static string CreateFile(string directoryPath, string subdirectoryPath, string fileName)
    {
        string fileDirectory = Path.Combine(directoryPath, subdirectoryPath);
        Directory.CreateDirectory(fileDirectory);
        string filePath = Path.Combine(fileDirectory, fileName);
        File.WriteAllBytes(filePath, [1, 2, 3]);

        return filePath;
    }
}
