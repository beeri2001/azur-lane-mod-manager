using AzurLaneModManager.Bundles.Identity;
using AzurLaneModManager.Bundles.Pictures;
using AzurLaneModManager.Tests.Support.Bundles;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Bundles.Tests;

/// <summary>
/// The picture of a bundle that holds one, such as a dock card or a loading screen's background: its largest texture.
/// </summary>
public sealed class UnityTextureReaderTests
{
    private readonly UnityTextureReader _reader = new UnityTextureReader(new UnityBundleSignatureChecker());

    [Fact]
    public void ReadsTheBundlesLargestTexture()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestPicture small = TestPicture.Factory.Solid(2, 2, 255, 0, 0);
        TestPicture large = TestPicture.Factory.TopAndBottom(4, 4, (0, 255, 0, 255), (0, 0, 255, 255));
        TestBundleWriter bundle = new TestBundleWriter
        {
            GamePath = "shipyardicon/test_ship",
            Objects = [TestObject.Factory.Texture(2, "small", small), TestObject.Factory.Texture(3, "large", large)]
        };
        string path = bundle.Write(Path.Combine(directory.Path, "test_ship"));

        UnityPicture? picture = _reader.ReadLargest(path);

        Assert.NotNull(picture);
        Assert.Equal((4, 4), (picture.Width, picture.Height));
        Assert.Equal(large.Pixels, picture.Pixels);
    }

    [Fact]
    public void ReadsATextureFromTheBundlesResourcePart()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestPicture background = TestPicture.Factory.TopAndBottom(4, 2, (0, 255, 0, 255), (0, 0, 255, 255));
        TestBundleWriter writer = new TestBundleWriter { GamePath = "loadingbg/bg_test" };
        TestBundleWriter bundle = new TestBundleWriter
        {
            GamePath = writer.GamePath,
            Objects = [TestObject.Factory.Texture(2, "bg_test", background, writer.StreamedDataPath)],
            StreamedData = TestObject.Factory.FlipRows(background)
        };
        string path = bundle.Write(Path.Combine(directory.Path, "bg_test"));

        UnityPicture? picture = _reader.ReadLargest(path);

        Assert.NotNull(picture);
        Assert.Equal(background.Pixels, picture.Pixels);
    }

    [Fact]
    public void ABundleWithoutATextureHasNoPicture()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string path = new TestBundleWriter().Write(Path.Combine(directory.Path, "test_ship"));

        Assert.Null(_reader.ReadLargest(path));
    }

    [Fact]
    public void AFileThatIsNotABundleHasNoPicture()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string path = Path.Combine(directory.Path, "notes");
        File.WriteAllText(path, "not a bundle");

        Assert.Null(_reader.ReadLargest(path));
    }
}
