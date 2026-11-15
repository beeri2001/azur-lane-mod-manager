using AssetsTools.NET;
using AzurLaneModManager.Bundles.Identity;
using AzurLaneModManager.Tests.Support.Bundles;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Bundles.Tests;

public sealed class UnityBundleIdentityReaderTests
{
    private readonly UnityBundleIdentityReader _reader = new UnityBundleIdentityReader(new UnityBundleSignatureChecker());

    [Theory]
    [InlineData(AssetBundleCompressionType.None)]
    [InlineData(AssetBundleCompressionType.LZ4)]
    [InlineData(AssetBundleCompressionType.LZMA)]
    public void ReadsWhatTheBundleSaysAboutItselfHoweverItIsCompressed(AssetBundleCompressionType compression)
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestBundleWriter bundle = new TestBundleWriter
        {
            GamePath = "painting/duyisibao",
            CabName = "CAB-447cfe3212a74b417b29b40e01fe61e2",
            EngineVersion = "2020.3.48f1",
            Dependencies = ["cab-529bd9ffaae201c0b371316bdee00a97", "cab-707563e1474d5e4f027239745d32cbc9"],
            ContainerPaths = ["assets/prefab/painting/duyisibao.prefab"]
        };
        string path = bundle.Write(Path.Combine(directory.Path, "renamed_file"), compression);

        UnityBundleReading reading = _reader.Read(path);

        Assert.Equal(UnityBundleRead.Read, reading.Result);
        Assert.NotNull(reading.Identity);
        Assert.Equal("painting/duyisibao", reading.Identity.GamePath);
        Assert.Equal("CAB-447cfe3212a74b417b29b40e01fe61e2", reading.Identity.CabName);
        Assert.Equal("2020.3.48f1", reading.Identity.EngineVersion);
        Assert.Equal(["cab-529bd9ffaae201c0b371316bdee00a97", "cab-707563e1474d5e4f027239745d32cbc9"], reading.Identity.Dependencies);
        Assert.Equal(["assets/prefab/painting/duyisibao.prefab"], reading.Identity.AssetPaths);
    }

    // A texture's bundle lists its picture twice, for the texture and its sprite.
    [Fact]
    public void ListsEachAssetPathOnce()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestBundleWriter bundle = new TestBundleWriter
        {
            ContainerPaths = ["assets/artresource/atlas/paintings/test_ship-mesh.asset", "assets/artresource/atlas/paintings/test_ship.png", "assets/artresource/atlas/paintings/test_ship.png"]
        };
        string path = bundle.Write(Path.Combine(directory.Path, "test_ship_tex"));

        UnityBundleReading reading = _reader.Read(path);

        Assert.NotNull(reading.Identity);
        Assert.Equal(["assets/artresource/atlas/paintings/test_ship-mesh.asset", "assets/artresource/atlas/paintings/test_ship.png"], reading.Identity.AssetPaths);
    }

    [Fact]
    public void AFileThatIsNotABundleIsNotRead()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string path = Path.Combine(directory.Path, "preview.png");
        File.WriteAllBytes(path, [0x89, (byte)'P', (byte)'N', (byte)'G', 13, 10, 26, 10]);

        UnityBundleReading reading = _reader.Read(path);

        Assert.Equal(UnityBundleRead.NotBundle, reading.Result);
        Assert.Null(reading.Identity);
    }

    [Fact]
    public void AFileThatIsGoneIsUnreadable()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();

        UnityBundleReading reading = _reader.Read(Path.Combine(directory.Path, "gone"));

        Assert.Equal(UnityBundleRead.Unreadable, reading.Result);
    }

    // Also shows that the file is closed again: the temporary directory cannot be deleted while it is open.
    [Theory]
    [InlineData(AssetBundleCompressionType.None)]
    [InlineData(AssetBundleCompressionType.LZ4)]
    [InlineData(AssetBundleCompressionType.LZMA)]
    public void ABundleCutShortIsDamaged(AssetBundleCompressionType compression)
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string path = new TestBundleWriter().Write(Path.Combine(directory.Path, "test_ship"), compression);
        byte[] content = File.ReadAllBytes(path);
        File.WriteAllBytes(path, content[..(content.Length * 2 / 3)]);

        UnityBundleReading reading = _reader.Read(path);

        Assert.Equal(UnityBundleRead.Damaged, reading.Result);
    }

    // A partial copy: the signature, and not even the rest of the header.
    [Fact]
    public void AFileWithOnlyTheSignatureIsDamaged()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string path = new TestBundleWriter().Write(Path.Combine(directory.Path, "test_ship"));
        File.WriteAllBytes(path, File.ReadAllBytes(path)[..12]);

        UnityBundleReading reading = _reader.Read(path);

        Assert.Equal(UnityBundleRead.Damaged, reading.Result);
    }

    [Fact]
    public void ABundleThatDoesNotNameItselfIsDamaged()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string path = new TestBundleWriter { ClassId = 49 }.Write(Path.Combine(directory.Path, "test_ship"));

        UnityBundleReading reading = _reader.Read(path);

        Assert.Equal(UnityBundleRead.Damaged, reading.Result);
    }
}
