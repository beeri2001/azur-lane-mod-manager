using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Bundles.Identity;
using AzurLaneModManager.Bundles.Paintings;
using AzurLaneModManager.Bundles.Pictures;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Previews;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Previews;
using AzurLaneModManager.Tests.Support.Bundles;
using AzurLaneModManager.Tests.Support;
using AzurLaneModManager.Tests.Support.Importing;

namespace AzurLaneModManager.Importing.Tests.Previews;

/// <summary>
/// A preview created from a mod's bundles, for a mod without one (user, 2026-10-22): the whole painting, or else the largest painting layer alone, or else the dock
///  card, or for a loading or login screen its background; otherwise none.
/// </summary>
public sealed class BundlePreviewCreatorTests
{
    private const string ModDirectory = "Test Mod";

    private readonly BundlePreviewCreator _creator;

    public BundlePreviewCreatorTests()
    {
        UnityBundleSignatureChecker signatureChecker = new UnityBundleSignatureChecker();
        _creator = new BundlePreviewCreator(new UnityPaintingReader(signatureChecker), new UnityPaintingComposer(), new UnityTextureReader(signatureChecker), new BundleNameParser());
    }

    [Fact]
    public void CreatesTheWholePaintingWhenTheModBringsAllItsLayers()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string modPath = Path.Combine(directory.Path, ModDirectory);
        CreatePainting("painting/test_ship", TestPicture.Factory.Solid(4, 4, 0, 255, 0)).Write(modPath);
        WriteDockCard(modPath);

        BundlePreview? preview = _creator.Create(PlanSingleMod(directory.Path).Files, TestContext.Current.CancellationToken);

        Assert.NotNull(preview);
        Assert.Equal(BundlePreviewSource.WholePainting, preview.Source);
        Assert.Equal((4, 4), (preview.Picture.Width, preview.Picture.Height));
        Assert.Equal((0, 255, 0, 255), At(preview.Picture, 1, 1));
    }

    // The painting relies on one of the game's own layer bundles, which the mod does not bring.
    [Fact]
    public void FallsBackToTheLargestLayerTheModBringsWhenThePaintingMissesOne()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string modPath = Path.Combine(directory.Path, ModDirectory);
        TestPaintingWriter painting = new TestPaintingWriter
        {
            GamePath = "painting/test_ship",
            RootLayer = new TestPaintingLayer { Name = "test_ship", Rect = TestRect.Factory.Stretched(), Texture = TestPicture.Factory.Solid(2, 2, 255, 0, 0) },
            Layers =
            [
                new TestPaintingLayer { Name = "test_ship_rw", Rect = TestRect.Factory.Centered(0, 0, 50, 50), Texture = TestPicture.Factory.Solid(6, 6, 0, 255, 0) },
                new TestPaintingLayer { Name = "test_ship_front", Rect = TestRect.Factory.Centered(0, 0, 10, 10), Texture = TestPicture.Factory.Solid(2, 2, 0, 0, 255), IsBundleWritten = false }
            ]
        };
        painting.Write(modPath);
        WriteDockCard(modPath);

        BundlePreview? preview = _creator.Create(PlanSingleMod(directory.Path).Files, TestContext.Current.CancellationToken);

        Assert.NotNull(preview);
        Assert.Equal(BundlePreviewSource.PaintingLayer, preview.Source);
        Assert.Equal((6, 6), (preview.Picture.Width, preview.Picture.Height));
        Assert.Equal((0, 255, 0, 255), At(preview.Picture, 3, 3));
    }

    [Fact]
    public void TheLargestLayerIsNotABackgroundWhenTheModBringsAnotherLayer()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string modPath = Path.Combine(directory.Path, ModDirectory);
        TestPaintingWriter painting = new TestPaintingWriter
        {
            GamePath = "painting/test_ship",
            RootLayer = new TestPaintingLayer { Name = "test_ship_bj", Rect = TestRect.Factory.Stretched(), Texture = TestPicture.Factory.Solid(20, 20, 255, 0, 0) },
            Layers =
            [
                new TestPaintingLayer { Name = "test_ship_rw", Rect = TestRect.Factory.Centered(0, 0, 50, 50), Texture = TestPicture.Factory.Solid(6, 6, 0, 255, 0) },
                new TestPaintingLayer { Name = "test_ship_front", Rect = TestRect.Factory.Centered(0, 0, 10, 10), Texture = TestPicture.Factory.Solid(2, 2, 0, 0, 255), IsBundleWritten = false }
            ]
        };
        painting.Write(modPath);

        BundlePreview? preview = _creator.Create(PlanSingleMod(directory.Path).Files, TestContext.Current.CancellationToken);

        Assert.NotNull(preview);
        Assert.Equal(BundlePreviewSource.PaintingLayer, preview.Source);
        Assert.Equal((0, 255, 0, 255), At(preview.Picture, 3, 3));
    }

    [Fact]
    public void TheLargestLayerIsABackgroundWhenTheModBringsNoOtherLayer()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string modPath = Path.Combine(directory.Path, ModDirectory);
        TestPaintingWriter painting = new TestPaintingWriter
        {
            GamePath = "painting/test_ship",
            RootLayer = new TestPaintingLayer { Name = "test_ship_bj", Rect = TestRect.Factory.Stretched(), Texture = TestPicture.Factory.Solid(4, 4, 255, 0, 0) },
            Layers = [new TestPaintingLayer { Name = "test_ship_rw", Rect = TestRect.Factory.Centered(0, 0, 50, 50), Texture = TestPicture.Factory.Solid(6, 6, 0, 255, 0), IsBundleWritten = false }]
        };
        painting.Write(modPath);

        BundlePreview? preview = _creator.Create(PlanSingleMod(directory.Path).Files, TestContext.Current.CancellationToken);

        Assert.NotNull(preview);
        Assert.Equal(BundlePreviewSource.PaintingLayer, preview.Source);
        Assert.Equal((255, 0, 0, 255), At(preview.Picture, 1, 1));
    }

    [Fact]
    public void FallsBackToTheDockCardWithoutAPainting()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string modPath = Path.Combine(directory.Path, ModDirectory);
        new TestBundleWriter { GamePath = "live2d/test_ship" }.Write(CreateFilePath(modPath, "live2d/test_ship"));
        WriteDockCard(modPath);

        BundlePreview? preview = _creator.Create(PlanSingleMod(directory.Path).Files, TestContext.Current.CancellationToken);

        Assert.NotNull(preview);
        Assert.Equal(BundlePreviewSource.DockCard, preview.Source);
        Assert.Equal((0, 0, 255, 255), At(preview.Picture, 0, 0));
    }

    [Fact]
    public void ALoadingScreenGetsItsBackground()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestPicture background = TestPicture.Factory.Solid(8, 4, 255, 255, 0);
        TestBundleWriter bundle = new TestBundleWriter
        {
            GamePath = "loadingbg/bg_test",
            Objects = [TestObject.Factory.Texture(2, "bg_test", background)]
        };
        bundle.Write(Path.Combine(directory.Path, "bg_test"));

        BundlePreview? preview = _creator.Create(PlanSingleMod(directory.Path).Files, TestContext.Current.CancellationToken);

        Assert.NotNull(preview);
        Assert.Equal(BundlePreviewSource.LoadingBackground, preview.Source);
        Assert.Equal(background.Pixels, preview.Picture.Pixels);
    }

    // The gallery's copy of a loading screen (gallerypic), with its thumbnail: the picture, as for the loading screen's own copy.
    [Fact]
    public void ALoadingScreenFromTheGalleryGetsItsPicture()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string modPath = Path.Combine(directory.Path, ModDirectory);
        TestPicture picture = TestPicture.Factory.Solid(8, 4, 255, 255, 0);
        TestBundleWriter pictureBundle = new TestBundleWriter
        {
            GamePath = "gallerypic/bg_test",
            Objects = [TestObject.Factory.Texture(2, "bg_test", picture)]
        };
        TestBundleWriter thumbnailBundle = new TestBundleWriter
        {
            GamePath = "gallerypic/bg_test_t",
            Objects = [TestObject.Factory.Texture(2, "bg_test_t", TestPicture.Factory.Solid(4, 8, 0, 255, 255))]
        };
        pictureBundle.Write(CreateFilePath(modPath, "gallerypic/bg_test"));
        thumbnailBundle.Write(CreateFilePath(modPath, "gallerypic/bg_test_t"));

        BundlePreview? preview = _creator.Create(PlanSingleMod(directory.Path).Files, TestContext.Current.CancellationToken);

        Assert.NotNull(preview);
        Assert.Equal(BundlePreviewSource.LoadingBackground, preview.Source);
        Assert.Equal(picture.Pixels, preview.Picture.Pixels);
    }

    [Fact]
    public void ALoadingScreenWithBothCopiesGetsTheLoadingScreensOwnPicture()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string modPath = Path.Combine(directory.Path, ModDirectory);
        TestPicture ownPicture = TestPicture.Factory.Solid(8, 4, 255, 255, 0);
        TestBundleWriter ownBundle = new TestBundleWriter
        {
            GamePath = "loadingbg/bg_test",
            Objects = [TestObject.Factory.Texture(2, "bg_test", ownPicture)]
        };
        TestBundleWriter galleryBundle = new TestBundleWriter
        {
            GamePath = "gallerypic/bg_test",
            Objects = [TestObject.Factory.Texture(2, "bg_test", TestPicture.Factory.Solid(8, 4, 0, 255, 255))]
        };
        ownBundle.Write(CreateFilePath(modPath, "loadingbg/bg_test"));
        galleryBundle.Write(CreateFilePath(modPath, "gallerypic/bg_test"));

        BundlePreview? preview = _creator.Create(PlanSingleMod(directory.Path).Files, TestContext.Current.CancellationToken);

        Assert.NotNull(preview);
        Assert.Equal(BundlePreviewSource.LoadingBackground, preview.Source);
        Assert.Equal(ownPicture.Pixels, preview.Picture.Pixels);
    }

    // Live2D and Spine textures are sprite sheets, no picture of the skin.
    [Fact]
    public void AModWithoutAPictureGetsNone()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string modPath = Path.Combine(directory.Path, ModDirectory);
        new TestBundleWriter { GamePath = "live2d/test_ship" }.Write(CreateFilePath(modPath, "live2d/test_ship"));

        BundlePreview? preview = _creator.Create(PlanSingleMod(directory.Path).Files, TestContext.Current.CancellationToken);

        Assert.Null(preview);
    }

    // "test_ship" before its variant without a background ("_n").
    [Fact]
    public void ChoosesThePlainPaintingOverItsVariants()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string modPath = Path.Combine(directory.Path, ModDirectory);
        CreatePainting("painting/test_ship_n", TestPicture.Factory.Solid(4, 4, 255, 0, 0)).Write(modPath);
        CreatePainting("painting/test_ship", TestPicture.Factory.Solid(4, 4, 0, 255, 0)).Write(modPath);

        BundlePreview? preview = _creator.Create(PlanSingleMod(directory.Path).Files, TestContext.Current.CancellationToken);

        Assert.NotNull(preview);
        Assert.Equal(BundlePreviewSource.WholePainting, preview.Source);
        Assert.Equal((0, 255, 0, 255), At(preview.Picture, 1, 1));
    }

    // A painting of one layer covering it, whose texture is drawn one to one.
    private static TestPaintingWriter CreatePainting(string gamePath, TestPicture texture)
    {
        string name = gamePath[(gamePath.LastIndexOf('/') + 1)..];
        return new TestPaintingWriter
        {
            GamePath = gamePath,
            Width = texture.Width,
            Height = texture.Height,
            RootLayer = new TestPaintingLayer { Name = name, Rect = TestRect.Factory.Stretched(), Texture = texture }
        };
    }

    private static void WriteDockCard(string modPath)
    {
        TestBundleWriter dockCard = new TestBundleWriter
        {
            GamePath = "shipyardicon/test_ship",
            Objects = [TestObject.Factory.Texture(2, "test_ship", TestPicture.Factory.Solid(3, 4, 0, 0, 255))]
        };
        dockCard.Write(CreateFilePath(modPath, "shipyardicon/test_ship"));
    }

    private static string CreateFilePath(string modPath, string gamePath)
    {
        string path = Path.Combine(modPath, gamePath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        return path;
    }

    private static ProposedMod PlanSingleMod(string path) =>
        Assert.Single(TestImportPlanner.Create().Plan(path, null, TestContext.Current.CancellationToken).Mods);

    private static (byte Red, byte Green, byte Blue, byte Alpha) At(UnityPicture picture, int x, int y) =>
        new TestPicture(picture.Width, picture.Height, picture.Pixels).At(x, y);
}
