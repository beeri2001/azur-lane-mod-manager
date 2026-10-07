using AzurLaneModManager.Core.Mods;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Core.Tests.Mods;

public sealed class ModFolderLayoutTests
{
    [Fact]
    public void BuildsTheFolderNameFromTheNameAndTheStartOfTheId()
    {
        Guid modId = Guid.Parse("3f9a12bc-aaaa-bbbb-cccc-1234567890ab");

        string folderName = ModFolderLayout.GetFolderName(modId, "Amagi - Throne of Fallen Petals");

        Assert.Equal("Amagi - Throne of Fallen Petals [3f9a12bc]", folderName);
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
        string folderName = ModFolderLayout.GetFolderName(Guid.NewGuid(), $"a{forbiddenCharacter}b");

        Assert.StartsWith("a_b [", folderName);
    }

    [Fact]
    public void CutsANameLongerThan80CharactersToEightyCharacters()
    {
        string longName = new string('a', 85);

        string folderName = ModFolderLayout.GetFolderName(Guid.NewGuid(), longName);

        Assert.StartsWith(new string('a', 80) + " [", folderName);
    }

    [Fact]
    public void RemovesTrailingDotsAndSpacesThatSurviveTheEightyCharacterCut()
    {
        string longName = new string('a', 78) + "...   ";

        string folderName = ModFolderLayout.GetFolderName(Guid.NewGuid(), longName);

        Assert.StartsWith(new string('a', 78) + " [", folderName);
    }

    [Fact]
    public void RemovesLeadingSpacesFromTheName()
    {
        string folderName = ModFolderLayout.GetFolderName(Guid.NewGuid(), "   Leading spaces");

        Assert.StartsWith("Leading spaces [", folderName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("...")]
    public void FallsBackToModWhenTheNameEndsUpEmpty(string name)
    {
        string folderName = ModFolderLayout.GetFolderName(Guid.NewGuid(), name);

        Assert.StartsWith("mod [", folderName);
    }

    [Theory]
    [InlineData("AssetBundles/live2d/x", "live2d/x")]
    [InlineData("assetbundles/live2d/x", "live2d/x")]
    [InlineData("AssetBundles\\live2d\\x", "live2d/x")]
    [InlineData("AssetBundles", "AssetBundles")]
    [InlineData("other/live2d/x", "other/live2d/x")]
    public void GetsTheRelativeFilePathFromTheTargetPath(string targetPath, string expectedRelativePath)
    {
        string relativePath = ModFolderLayout.GetRelativeFilePath(targetPath);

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
        Assert.Throws<InvalidDataException>(() => ModFolderLayout.GetRelativeFilePath(targetPath));
    }

    [Theory]
    [InlineData("image/png", ".png")]
    [InlineData("IMAGE/JPEG", ".jpg")]
    [InlineData("image/gif", ".img")]
    [InlineData(null, ".img")]
    public void GetsThePreviewExtensionFromTheContentType(string? contentType, string expectedExtension)
    {
        string extension = ModFolderLayout.GetPreviewExtension(contentType);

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
        string contentType = ModFolderLayout.GetPreviewContentType(path);

        Assert.Equal(expectedContentType, contentType);
    }

    [Fact]
    public void FindsThePreviewImageInAFolder()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string previewPath = Path.Combine(directory.Path, "preview.png");
        File.WriteAllBytes(previewPath, []);

        string? preview = ModFolderLayout.FindPreview(directory.Path);

        Assert.Equal(previewPath, preview);
    }

    [Fact]
    public void IgnoresAnIncompletePreviewDownload()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        File.WriteAllBytes(Path.Combine(directory.Path, "preview.png.download"), []);

        string? preview = ModFolderLayout.FindPreview(directory.Path);

        Assert.Null(preview);
    }

    [Fact]
    public void ReturnsNullForAFolderWithoutAPreview()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();

        string? preview = ModFolderLayout.FindPreview(directory.Path);

        Assert.Null(preview);
    }

    [Fact]
    public void ReturnsNullForAFolderThatDoesNotExist()
    {
        string? preview = ModFolderLayout.FindPreview(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));

        Assert.Null(preview);
    }
}
