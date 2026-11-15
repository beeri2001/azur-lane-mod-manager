using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Mods.Tests.Directories;

public sealed class ModDirectoryLayoutTests
{
    private readonly ModDirectoryLayout _modDirectoryLayout = new ModDirectoryLayout();

    [Fact]
    public void BuildsTheDirectoryNameFromTheNameAndTheStartOfTheId()
    {
        Guid modId = Guid.Parse("3f9a12bc-aaaa-bbbb-cccc-1234567890ab");

        string directoryName = _modDirectoryLayout.GetDirectoryName(modId, "Amagi - Throne of Fallen Petals");

        Assert.Equal("Amagi - Throne of Fallen Petals [3f9a12bc]", directoryName);
    }

    [Theory]
    [InlineData('<')]
    [InlineData('>')]
    [InlineData(':')]
    [InlineData('"')]
    [InlineData('/')]
    [InlineData('\\')]
    [InlineData('|')]
    [InlineData('?')]
    [InlineData('*')]
    [InlineData('\u0001')]
    public void ReplacesForbiddenAndControlCharactersInTheName(char forbiddenCharacter)
    {
        string directoryName = _modDirectoryLayout.GetDirectoryName(Guid.NewGuid(), $"a{forbiddenCharacter}b");

        Assert.StartsWith("a_b [", directoryName);
    }

    [Fact]
    public void CutsANameLongerThan80CharactersToEightyCharacters()
    {
        string longName = new string('a', 85);

        string directoryName = _modDirectoryLayout.GetDirectoryName(Guid.NewGuid(), longName);

        Assert.StartsWith(new string('a', 80) + " [", directoryName);
    }

    [Fact]
    public void RemovesTrailingDotsAndSpacesThatSurviveTheEightyCharacterCut()
    {
        string longName = new string('a', 78) + "...   ";

        string directoryName = _modDirectoryLayout.GetDirectoryName(Guid.NewGuid(), longName);

        Assert.StartsWith(new string('a', 78) + " [", directoryName);
    }

    [Fact]
    public void RemovesLeadingSpacesFromTheName()
    {
        string directoryName = _modDirectoryLayout.GetDirectoryName(Guid.NewGuid(), "   Leading spaces");

        Assert.StartsWith("Leading spaces [", directoryName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("...")]
    public void FallsBackToModWhenTheNameEndsUpEmpty(string name)
    {
        string directoryName = _modDirectoryLayout.GetDirectoryName(Guid.NewGuid(), name);

        Assert.StartsWith("mod [", directoryName);
    }

    [Theory]
    [InlineData("AssetBundles/live2d/x", "live2d/x")]
    [InlineData("assetbundles/live2d/x", "live2d/x")]
    [InlineData("AssetBundles\\live2d\\x", "live2d/x")]
    [InlineData("AssetBundles", "AssetBundles")]
    [InlineData("other/live2d/x", "other/live2d/x")]
    public void GetsTheRelativeFilePathFromTheTargetPath(string targetPath, string expectedRelativePath)
    {
        string relativePath = _modDirectoryLayout.GetRelativeFilePath(targetPath);

        Assert.Equal(expectedRelativePath, relativePath);
    }

    [Theory]
    [InlineData("AssetBundles/../../outside")]
    [InlineData("AssetBundles/./x")]
    [InlineData("/AssetBundles/x")]
    [InlineData("AssetBundles/x/")]
    [InlineData("AssetBundles//x")]
    [InlineData("C:/x")]
    public void ThrowsForAnInvalidTargetPath(string targetPath)
    {
        Assert.Throws<InvalidDataException>(() => _modDirectoryLayout.GetRelativeFilePath(targetPath));
    }

    // The unused files have that directory to themselves, as the Api's edits have theirs.
    [Theory]
    [InlineData("AssetBundles/unused/x")]
    [InlineData("Unused/x")]
    [InlineData("AssetBundles/.edit/x")]
    public void ThrowsForATargetPathInADirectoryTheModKeepsForItself(string targetPath)
    {
        Assert.Throws<InvalidDataException>(() => _modDirectoryLayout.GetRelativeFilePath(targetPath));
    }

    [Theory]
    [InlineData("readme.txt", "readme.txt")]
    [InlineData("notes\\readme.txt", "notes/readme.txt")]
    [InlineData("live2d/broken_bundle", "live2d/broken_bundle")]
    public void NormalizesAnUnusedFilesPathAndPutsItInTheUnusedDirectory(string path, string expectedPath)
    {
        string normalizedPath = _modDirectoryLayout.NormalizeUnusedFilePath(path);
        string relativePath = _modDirectoryLayout.GetRelativeUnusedFilePath(path);

        Assert.Equal(expectedPath, normalizedPath);
        Assert.Equal($"{ModDirectoryNames.UnusedDirectoryName}/{expectedPath}", relativePath);
    }

    [Theory]
    [InlineData("")]
    [InlineData("../outside.txt")]
    [InlineData("notes/./readme.txt")]
    [InlineData("/readme.txt")]
    [InlineData("notes/")]
    [InlineData("notes//readme.txt")]
    [InlineData("C:/readme.txt")]
    [InlineData("read\u0000me.txt")]
    public void ThrowsForAnInvalidUnusedFilePath(string path)
    {
        Assert.Throws<InvalidDataException>(() => _modDirectoryLayout.NormalizeUnusedFilePath(path));
    }

    [Theory]
    [InlineData("image/png", ".png")]
    [InlineData("IMAGE/JPEG", ".jpg")]
    [InlineData("image/gif", ".img")]
    [InlineData(null, ".img")]
    public void GetsThePreviewExtensionFromTheContentType(string? contentType, string expectedExtension)
    {
        string extension = _modDirectoryLayout.GetPreviewExtension(contentType);

        Assert.Equal(expectedExtension, extension);
    }

    [Theory]
    [InlineData("preview.png", "image/png")]
    [InlineData("preview.PNG", "image/png")]
    [InlineData("preview.jpg", "image/jpeg")]
    [InlineData("preview.JPG", "image/jpeg")]
    [InlineData("preview.jpeg", "image/jpeg")]
    [InlineData("preview.gif", "application/octet-stream")]
    public void GetsThePreviewContentTypeFromThePath(string path, string expectedContentType)
    {
        string contentType = _modDirectoryLayout.GetPreviewContentType(path);

        Assert.Equal(expectedContentType, contentType);
    }

    [Fact]
    public void FindsThePreviewImageInADirectory()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string previewPath = Path.Combine(directory.Path, "preview.png");
        File.WriteAllBytes(previewPath, []);

        string? preview = _modDirectoryLayout.FindPreview(directory.Path);

        Assert.Equal(previewPath, preview);
    }

    [Fact]
    public void IgnoresAnIncompletePreviewDownload()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        File.WriteAllBytes(Path.Combine(directory.Path, "preview.png.download"), []);

        string? preview = _modDirectoryLayout.FindPreview(directory.Path);

        Assert.Null(preview);
    }

    [Fact]
    public void ReturnsNullForADirectoryWithoutAPreview()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();

        string? preview = _modDirectoryLayout.FindPreview(directory.Path);

        Assert.Null(preview);
    }

    [Fact]
    public void ReturnsNullForADirectoryThatDoesNotExist()
    {
        string? preview = _modDirectoryLayout.FindPreview(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));

        Assert.Null(preview);
    }
}
