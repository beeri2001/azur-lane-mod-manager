using AzurLaneModManager.Mods;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.ApiContract.Tests.Mods;

public sealed class ModDirectoryLayoutTests
{
    [Fact]
    public void BuildsTheDirectoryNameFromTheNameAndTheStartOfTheId()
    {
        Guid modId = Guid.Parse("3f9a12bc-aaaa-bbbb-cccc-1234567890ab");

        string directoryName = ModDirectoryLayout.GetDirectoryName(modId, "Amagi - Throne of Fallen Petals");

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
        string directoryName = ModDirectoryLayout.GetDirectoryName(Guid.NewGuid(), $"a{forbiddenCharacter}b");

        Assert.StartsWith("a_b [", directoryName);
    }

    [Fact]
    public void CutsANameLongerThan80CharactersToEightyCharacters()
    {
        string longName = new string('a', 85);

        string directoryName = ModDirectoryLayout.GetDirectoryName(Guid.NewGuid(), longName);

        Assert.StartsWith(new string('a', 80) + " [", directoryName);
    }

    [Fact]
    public void RemovesTrailingDotsAndSpacesThatSurviveTheEightyCharacterCut()
    {
        string longName = new string('a', 78) + "...   ";

        string directoryName = ModDirectoryLayout.GetDirectoryName(Guid.NewGuid(), longName);

        Assert.StartsWith(new string('a', 78) + " [", directoryName);
    }

    [Fact]
    public void RemovesLeadingSpacesFromTheName()
    {
        string directoryName = ModDirectoryLayout.GetDirectoryName(Guid.NewGuid(), "   Leading spaces");

        Assert.StartsWith("Leading spaces [", directoryName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("...")]
    public void FallsBackToModWhenTheNameEndsUpEmpty(string name)
    {
        string directoryName = ModDirectoryLayout.GetDirectoryName(Guid.NewGuid(), name);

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
        string relativePath = ModDirectoryLayout.GetRelativeFilePath(targetPath);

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
        Assert.Throws<InvalidDataException>(() => ModDirectoryLayout.GetRelativeFilePath(targetPath));
    }

    [Theory]
    [InlineData("image/png", ".png")]
    [InlineData("IMAGE/JPEG", ".jpg")]
    [InlineData("image/gif", ".img")]
    [InlineData(null, ".img")]
    public void GetsThePreviewExtensionFromTheContentType(string? contentType, string expectedExtension)
    {
        string extension = ModDirectoryLayout.GetPreviewExtension(contentType);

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
        string contentType = ModDirectoryLayout.GetPreviewContentType(path);

        Assert.Equal(expectedContentType, contentType);
    }

    [Fact]
    public void FindsThePreviewImageInADirectory()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string previewPath = Path.Combine(directory.Path, "preview.png");
        File.WriteAllBytes(previewPath, []);

        string? preview = ModDirectoryLayout.FindPreview(directory.Path);

        Assert.Equal(previewPath, preview);
    }

    [Fact]
    public void IgnoresAnIncompletePreviewDownload()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        File.WriteAllBytes(Path.Combine(directory.Path, "preview.png.download"), []);

        string? preview = ModDirectoryLayout.FindPreview(directory.Path);

        Assert.Null(preview);
    }

    [Fact]
    public void ReturnsNullForADirectoryWithoutAPreview()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();

        string? preview = ModDirectoryLayout.FindPreview(directory.Path);

        Assert.Null(preview);
    }

    [Fact]
    public void ReturnsNullForADirectoryThatDoesNotExist()
    {
        string? preview = ModDirectoryLayout.FindPreview(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));

        Assert.Null(preview);
    }
}
