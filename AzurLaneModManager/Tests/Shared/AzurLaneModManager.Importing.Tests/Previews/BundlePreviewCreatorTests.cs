using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Bundles.Identity;
using AzurLaneModManager.Bundles.Paintings;
using AzurLaneModManager.Bundles.Pictures;
using AzurLaneModManager.Bundles.Screens;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Previews;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Previews;
using AzurLaneModManager.Tests.Support.Bundles;
using AzurLaneModManager.Tests.Support;
using AzurLaneModManager.Tests.Support.Importing;

namespace AzurLaneModManager.Importing.Tests.Previews;

/// <summary>
/// A preview created from a mod's bundles, for a mod without one (user, 2026-10-22): the whole painting, or else the painting the mod's own layout, or else the game's
///  own layout (a reference file the phone sent), puts together from the mod's layers (both user, 2026-12-01), or else the largest painting layer alone (a character layer first, user, 2026-12-01), or
///  else the dock card, or for a loading or login screen its background; otherwise none.
/// </summary>
public sealed class BundlePreviewCreatorTests
{
    private const string ModDirectory = "Test Mod";

    private readonly BundlePreviewCreator _creator;

    public BundlePreviewCreatorTests()
    {
        UnityBundleSignatureChecker signatureChecker = new UnityBundleSignatureChecker();
        _creator = new BundlePreviewCreator(
            new UnityPaintingReader(signatureChecker),
            new UnityPaintingComposer(),
            new UnityTextureReader(signatureChecker),
            new UnityScreenReader(signatureChecker),
            new BundleNameParser());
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

    // The painting relies on one of the game's own layer bundles, which the mod does not bring: it is drawn without it (user, 2026-12-01).
    [Fact]
    public void DrawsTheModsOwnLayoutWithoutTheLayersTheModDoesNotBring()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string modPath = Path.Combine(directory.Path, ModDirectory);
        TestPaintingWriter painting = new TestPaintingWriter
        {
            GamePath = "painting/test_ship",
            Width = 4,
            Height = 4,
            RootLayer = new TestPaintingLayer { Name = "test_ship", Rect = TestRect.Factory.Stretched(), Texture = TestPicture.Factory.Solid(4, 4, 255, 0, 0) },
            Layers =
            [
                new TestPaintingLayer { Name = "test_ship_rw", Rect = TestRect.Factory.Centered(0, 0, 2, 2), Texture = TestPicture.Factory.Solid(2, 2, 0, 255, 0) },
                new TestPaintingLayer { Name = "test_ship_front", Rect = TestRect.Factory.Centered(0, 0, 2, 2), Texture = TestPicture.Factory.Solid(2, 2, 0, 0, 255), IsBundleWritten = false }
            ]
        };
        painting.Write(modPath);
        WriteDockCard(modPath);

        BundlePreview? preview = _creator.Create(PlanSingleMod(directory.Path).Files, TestContext.Current.CancellationToken);

        Assert.NotNull(preview);
        Assert.Equal(BundlePreviewSource.PresentLayers, preview.Source);
        Assert.Equal((4, 4), (preview.Picture.Width, preview.Picture.Height));
        Assert.Equal((255, 0, 0, 255), At(preview.Picture, 0, 0));
        Assert.Equal((0, 255, 0, 255), At(preview.Picture, 2, 2));
    }

    // Of the mod's own layouts, the one with the most of its layers in the mod is drawn.
    [Fact]
    public void TheModsOwnLayoutWithTheMostOfItsLayersIsChosen()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string modPath = Path.Combine(directory.Path, ModDirectory);
        TestPaintingWriter plain = new TestPaintingWriter
        {
            GamePath = "painting/test_ship",
            Width = 4,
            Height = 4,
            RootLayer = new TestPaintingLayer { Name = "test_ship_rw", Rect = TestRect.Factory.Stretched(), Texture = TestPicture.Factory.Solid(4, 4, 0, 255, 0) },
            Layers = [new TestPaintingLayer { Name = "test_ship_front", Rect = TestRect.Factory.Centered(0, 0, 2, 2), Texture = TestPicture.Factory.Solid(2, 2, 0, 0, 255), IsBundleWritten = false }]
        };
        TestPaintingWriter withoutBackground = new TestPaintingWriter
        {
            GamePath = "painting/test_ship_n",
            Width = 4,
            Height = 4,
            RootLayer = new TestPaintingLayer { Name = "test_ship_n_rw", Rect = TestRect.Factory.Stretched(), Texture = TestPicture.Factory.Solid(4, 4, 0, 0, 255) },
            Layers =
            [
                new TestPaintingLayer { Name = "test_ship_n_bj", Rect = TestRect.Factory.Centered(0, 0, 2, 2), Texture = TestPicture.Factory.Solid(2, 2, 255, 0, 0) },
                new TestPaintingLayer { Name = "test_ship_n_front", Rect = TestRect.Factory.Centered(0, 0, 2, 2), Texture = TestPicture.Factory.Solid(2, 2, 0, 255, 0), IsBundleWritten = false }
            ]
        };
        plain.Write(modPath);
        withoutBackground.Write(modPath);

        BundlePreview? preview = _creator.Create(PlanSingleMod(directory.Path).Files, TestContext.Current.CancellationToken);

        Assert.NotNull(preview);
        Assert.Equal(BundlePreviewSource.PresentLayers, preview.Source);
        Assert.Equal((0, 0, 255, 255), At(preview.Picture, 0, 0));
        Assert.Equal((255, 0, 0, 255), At(preview.Picture, 2, 2));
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
        WriteLayersOnly(painting, modPath);

        BundlePreview? preview = _creator.Create(PlanSingleMod(directory.Path).Files, TestContext.Current.CancellationToken);

        Assert.NotNull(preview);
        Assert.Equal(BundlePreviewSource.PaintingLayer, preview.Source);
        Assert.Equal((0, 255, 0, 255), At(preview.Picture, 3, 3));
    }

    // Modded game files bring a painting's layers without its layout file; the plain layer can then be what goes behind the character, and larger than her layer
    //  (user, 2026-12-01: Unryuu's preview showed her background alone).
    [Fact]
    public void TheCharacterLayerIsShownBeforeALargerPlainLayer()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string modPath = Path.Combine(directory.Path, ModDirectory);
        TestPaintingWriter painting = new TestPaintingWriter
        {
            GamePath = "painting/test_ship",
            RootLayer = new TestPaintingLayer { Name = "test_ship", Rect = TestRect.Factory.Stretched(), Texture = TestPicture.Factory.Solid(20, 20, 255, 0, 0) },
            Layers =
            [
                new TestPaintingLayer { Name = "test_ship_rw", Rect = TestRect.Factory.Centered(0, 0, 50, 50), Texture = TestPicture.Factory.Solid(6, 6, 0, 255, 0) },
                new TestPaintingLayer { Name = "test_ship_front", Rect = TestRect.Factory.Centered(0, 0, 10, 10), Texture = TestPicture.Factory.Solid(2, 2, 0, 0, 255), IsBundleWritten = false }
            ]
        };
        WriteLayersOnly(painting, modPath);

        BundlePreview? preview = _creator.Create(PlanSingleMod(directory.Path).Files, TestContext.Current.CancellationToken);

        Assert.NotNull(preview);
        Assert.Equal(BundlePreviewSource.PaintingLayer, preview.Source);
        Assert.Equal((6, 6), (preview.Picture.Width, preview.Picture.Height));
        Assert.Equal((0, 255, 0, 255), At(preview.Picture, 3, 3));
    }

    // The character layer of the painting without background ("_n") or of the censored one ("_hx") only when the plain one is not there.
    [Fact]
    public void ThePlainCharacterLayerIsShownBeforeItsVariants()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string modPath = Path.Combine(directory.Path, ModDirectory);
        TestPaintingWriter painting = new TestPaintingWriter
        {
            GamePath = "painting/test_ship",
            RootLayer = new TestPaintingLayer { Name = "test_ship_n_rw", Rect = TestRect.Factory.Stretched(), Texture = TestPicture.Factory.Solid(20, 20, 255, 0, 0) },
            Layers =
            [
                new TestPaintingLayer { Name = "test_ship_rw_hx", Rect = TestRect.Factory.Centered(0, 0, 50, 50), Texture = TestPicture.Factory.Solid(12, 12, 0, 0, 255) },
                new TestPaintingLayer { Name = "test_ship_rw", Rect = TestRect.Factory.Centered(0, 0, 50, 50), Texture = TestPicture.Factory.Solid(6, 6, 0, 255, 0) },
                new TestPaintingLayer { Name = "test_ship_front", Rect = TestRect.Factory.Centered(0, 0, 10, 10), Texture = TestPicture.Factory.Solid(2, 2, 0, 0, 255), IsBundleWritten = false }
            ]
        };
        WriteLayersOnly(painting, modPath);

        BundlePreview? preview = _creator.Create(PlanSingleMod(directory.Path).Files, TestContext.Current.CancellationToken);

        Assert.NotNull(preview);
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
        WriteLayersOnly(painting, modPath);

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

    // The screen as the game shows it, put together from its prefab, not one of its textures: here a green ship over a red background that stretches over the screen.
    [Fact]
    public void AFactionLoadingScreenGetsItsScreen()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string modPath = Path.Combine(directory.Path, ModDirectory);
        TestBundleWriter screenBundle = new TestBundleWriter
        {
            GamePath = "newloading/loading_04",
            Objects =
            [
                TestObject.Factory.GameObject(101, "Loading_04", true, [102]),
                TestObject.Factory.RectTransform(102, 101, 0, [121, 131], TestRect.Factory.Stretched()),
                TestObject.Factory.GameObject(120, "bg_04", true, [121, 122]),
                TestObject.Factory.RectTransform(121, 120, 102, [], TestRect.Factory.Stretched()),
                TestObject.Factory.Image(122, 120, true, 0, 111, 0, 2, 2),
                TestObject.Factory.GameObject(130, "qiye", true, [131, 132]),
                TestObject.Factory.RectTransform(131, 130, 102, [], TestRect.Factory.Centered(0, 0, 960, 540)),
                TestObject.Factory.Image(132, 130, true, 0, 113, 0, 2, 2),
                TestObject.Factory.Texture(110, "tex_loading_04_bg", TestPicture.Factory.Solid(2, 2, 255, 0, 0)),
                TestObject.Factory.Sprite(111, "tex_loading_04_bg", 110, 0, 0, 2, 2),
                TestObject.Factory.Texture(112, "tex_loading_04_char", TestPicture.Factory.Solid(2, 2, 0, 255, 0)),
                TestObject.Factory.Sprite(113, "tex_loading_04_char", 112, 0, 0, 2, 2)
            ]
        };
        screenBundle.Write(CreateFilePath(modPath, "newloading/loading_04"));

        BundlePreview? preview = _creator.Create(PlanSingleMod(directory.Path).Files, TestContext.Current.CancellationToken);

        Assert.NotNull(preview);
        Assert.Equal(BundlePreviewSource.FactionLoadingScreen, preview.Source);
        UnityPicture picture = preview.Picture;
        Assert.Equal((255, 0, 0, 255), At(picture, 0, 0));
        Assert.Equal((0, 255, 0, 255), At(picture, picture.Width / 2, picture.Height / 2));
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

    // Modded game files bring a painting's layers without its layout file; the phone sends the game's own layout with them, as a reference (user, 2026-12-01).
    [Fact]
    public void AReferenceLayoutPutsTheModsLayersTogether()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        using TemporaryDirectory referenceDirectory = new TemporaryDirectory();
        string modPath = Path.Combine(directory.Path, ModDirectory);
        TestPaintingWriter painting = new TestPaintingWriter
        {
            GamePath = "painting/test_ship",
            Width = 4,
            Height = 4,
            RootLayer = new TestPaintingLayer { Name = "test_ship", Rect = TestRect.Factory.Stretched(), Texture = TestPicture.Factory.Solid(4, 4, 255, 0, 0) },
            Layers = [new TestPaintingLayer { Name = "test_ship_rw", Rect = TestRect.Factory.Centered(0, 0, 2, 2), Texture = TestPicture.Factory.Solid(2, 2, 0, 255, 0) }]
        };
        WriteWithReferenceLayout(painting, modPath, referenceDirectory.Path);

        BundlePreview? preview = _creator.Create(PlanSingleMod(directory.Path).Files, referenceDirectory.Path, TestContext.Current.CancellationToken);

        Assert.NotNull(preview);
        Assert.Equal(BundlePreviewSource.ReferencePainting, preview.Source);
        Assert.Equal((4, 4), (preview.Picture.Width, preview.Picture.Height));
        Assert.Equal((255, 0, 0, 255), At(preview.Picture, 0, 0));
        Assert.Equal((0, 255, 0, 255), At(preview.Picture, 2, 2));
    }

    // A layer the mod does not change is the game's own, and not sent: the painting is drawn without it (user, 2026-12-01).
    [Fact]
    public void AReferenceLayoutLeavesOutTheLayersTheModDoesNotBring()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        using TemporaryDirectory referenceDirectory = new TemporaryDirectory();
        string modPath = Path.Combine(directory.Path, ModDirectory);
        TestPaintingWriter painting = new TestPaintingWriter
        {
            GamePath = "painting/test_ship",
            Width = 4,
            Height = 4,
            RootLayer = new TestPaintingLayer { Name = "test_ship", Rect = TestRect.Factory.Stretched(), Texture = TestPicture.Factory.Solid(4, 4, 255, 0, 0) },
            Layers = [new TestPaintingLayer { Name = "test_ship_rw", Rect = TestRect.Factory.Centered(0, 0, 2, 2), Texture = TestPicture.Factory.Solid(2, 2, 0, 255, 0), IsBundleWritten = false }]
        };
        WriteWithReferenceLayout(painting, modPath, referenceDirectory.Path);

        BundlePreview? preview = _creator.Create(PlanSingleMod(directory.Path).Files, referenceDirectory.Path, TestContext.Current.CancellationToken);

        Assert.NotNull(preview);
        Assert.Equal(BundlePreviewSource.ReferencePainting, preview.Source);
        Assert.Equal((4, 4), (preview.Picture.Width, preview.Picture.Height));
        Assert.Equal((255, 0, 0, 255), At(preview.Picture, 2, 2));
    }

    [Fact]
    public void TheReferenceLayoutWithTheMostOfTheModsLayersIsChosen()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        using TemporaryDirectory referenceDirectory = new TemporaryDirectory();
        string modPath = Path.Combine(directory.Path, ModDirectory);
        TestPaintingWriter plain = new TestPaintingWriter
        {
            GamePath = "painting/test_ship",
            Width = 4,
            Height = 4,
            RootLayer = new TestPaintingLayer { Name = "test_ship_rw", Rect = TestRect.Factory.Stretched(), Texture = TestPicture.Factory.Solid(4, 4, 0, 255, 0) }
        };
        TestPaintingWriter withoutBackground = new TestPaintingWriter
        {
            GamePath = "painting/test_ship_n",
            Width = 4,
            Height = 4,
            RootLayer = new TestPaintingLayer { Name = "test_ship_n_rw", Rect = TestRect.Factory.Stretched(), Texture = TestPicture.Factory.Solid(4, 4, 0, 0, 255) },
            Layers = [new TestPaintingLayer { Name = "test_ship_n_bj", Rect = TestRect.Factory.Centered(0, 0, 2, 2), Texture = TestPicture.Factory.Solid(2, 2, 255, 0, 0) }]
        };
        WriteWithReferenceLayout(plain, modPath, referenceDirectory.Path);
        WriteWithReferenceLayout(withoutBackground, modPath, referenceDirectory.Path);

        BundlePreview? preview = _creator.Create(PlanSingleMod(directory.Path).Files, referenceDirectory.Path, TestContext.Current.CancellationToken);

        Assert.NotNull(preview);
        Assert.Equal(BundlePreviewSource.ReferencePainting, preview.Source);
        Assert.Equal((0, 0, 255, 255), At(preview.Picture, 0, 0));
        Assert.Equal((255, 0, 0, 255), At(preview.Picture, 2, 2));
    }

    [Fact]
    public void ThePlainReferenceLayoutWinsATie()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        using TemporaryDirectory referenceDirectory = new TemporaryDirectory();
        string modPath = Path.Combine(directory.Path, ModDirectory);
        TestPaintingWriter withoutBackground = new TestPaintingWriter
        {
            GamePath = "painting/test_ship_n",
            Width = 4,
            Height = 4,
            RootLayer = new TestPaintingLayer { Name = "test_ship_n_rw", Rect = TestRect.Factory.Stretched(), Texture = TestPicture.Factory.Solid(4, 4, 0, 0, 255) }
        };
        TestPaintingWriter plain = new TestPaintingWriter
        {
            GamePath = "painting/test_ship",
            Width = 4,
            Height = 4,
            RootLayer = new TestPaintingLayer { Name = "test_ship_rw", Rect = TestRect.Factory.Stretched(), Texture = TestPicture.Factory.Solid(4, 4, 0, 255, 0) }
        };
        WriteWithReferenceLayout(withoutBackground, modPath, referenceDirectory.Path);
        WriteWithReferenceLayout(plain, modPath, referenceDirectory.Path);

        BundlePreview? preview = _creator.Create(PlanSingleMod(directory.Path).Files, referenceDirectory.Path, TestContext.Current.CancellationToken);

        Assert.NotNull(preview);
        Assert.Equal((0, 255, 0, 255), At(preview.Picture, 0, 0));
    }

    [Fact]
    public void TheModsOwnLayoutComesBeforeAReference()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        using TemporaryDirectory referenceDirectory = new TemporaryDirectory();
        using TemporaryDirectory otherDirectory = new TemporaryDirectory();
        string modPath = Path.Combine(directory.Path, ModDirectory);
        CreatePainting("painting/test_ship", TestPicture.Factory.Solid(4, 4, 0, 255, 0)).Write(modPath);
        TestPaintingWriter reference = new TestPaintingWriter
        {
            GamePath = "painting/test_ship",
            Width = 8,
            Height = 8,
            RootLayer = new TestPaintingLayer { Name = "test_ship", Rect = TestRect.Factory.Stretched(), Texture = TestPicture.Factory.Solid(4, 4, 0, 255, 0) }
        };
        WriteWithReferenceLayout(reference, otherDirectory.Path, referenceDirectory.Path);

        BundlePreview? preview = _creator.Create(PlanSingleMod(directory.Path).Files, referenceDirectory.Path, TestContext.Current.CancellationToken);

        Assert.NotNull(preview);
        Assert.Equal(BundlePreviewSource.WholePainting, preview.Source);
        Assert.Equal((4, 4), (preview.Picture.Width, preview.Picture.Height));
    }

    // A reference layout of the same skin that uses none of the mod's layers is no candidate.
    [Fact]
    public void WithoutAReferenceLayoutThatUsesTheModsLayersTheLargestLayerIsShown()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        using TemporaryDirectory referenceDirectory = new TemporaryDirectory();
        string modPath = Path.Combine(directory.Path, ModDirectory);
        TestPaintingWriter reference = new TestPaintingWriter
        {
            GamePath = "painting/test_ship",
            RootLayer = new TestPaintingLayer { Name = "test_ship_front", Rect = TestRect.Factory.Stretched(), Texture = TestPicture.Factory.Solid(4, 4, 255, 0, 0), IsBundleWritten = false }
        };
        TestPaintingWriter modded = new TestPaintingWriter
        {
            GamePath = "painting/test_ship_layers",
            RootLayer = new TestPaintingLayer { Name = "test_ship_rw", Rect = TestRect.Factory.Stretched(), Texture = TestPicture.Factory.Solid(6, 6, 0, 255, 0) }
        };
        WriteWithReferenceLayout(reference, modPath, referenceDirectory.Path);
        WriteLayersOnly(modded, modPath);

        BundlePreview? preview = _creator.Create(PlanSingleMod(directory.Path).Files, referenceDirectory.Path, TestContext.Current.CancellationToken);

        Assert.NotNull(preview);
        Assert.Equal(BundlePreviewSource.PaintingLayer, preview.Source);
        Assert.Equal((6, 6), (preview.Picture.Width, preview.Picture.Height));
    }

    // A modded face bundle rebuilt under a new CAB name is no longer the one the layout's face piece names; its lowest-numbered expression is laid into the piece
    //  (user, 2026-12-09).
    [Fact]
    public void TheModsFaceBundleFillsTheFacePieceOfItsOwnLayout()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string modPath = Path.Combine(directory.Path, ModDirectory);
        CreatePaintingWithFacePiece("painting/test_ship").Write(modPath);
        WriteFaceBundle(modPath, "paintingface/test_ship", ("2", TestPicture.Factory.Solid(2, 2, 0, 0, 255)), ("1", TestPicture.Factory.Solid(2, 2, 0, 255, 0)));

        BundlePreview? preview = _creator.Create(PlanSingleMod(directory.Path).Files, TestContext.Current.CancellationToken);

        Assert.NotNull(preview);
        Assert.Equal(BundlePreviewSource.WholePainting, preview.Source);
        Assert.Equal((255, 0, 0, 255), At(preview.Picture, 0, 0));
        Assert.Equal((0, 255, 0, 255), At(preview.Picture, 2, 2));
    }

    [Fact]
    public void TheModsFaceBundleFillsTheFacePieceOfAReferenceLayout()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        using TemporaryDirectory referenceDirectory = new TemporaryDirectory();
        string modPath = Path.Combine(directory.Path, ModDirectory);
        WriteWithReferenceLayout(CreatePaintingWithFacePiece("painting/test_ship"), modPath, referenceDirectory.Path);
        WriteFaceBundle(modPath, "paintingface/test_ship", ("1", TestPicture.Factory.Solid(2, 2, 0, 255, 0)));

        BundlePreview? preview = _creator.Create(PlanSingleMod(directory.Path).Files, referenceDirectory.Path, TestContext.Current.CancellationToken);

        Assert.NotNull(preview);
        Assert.Equal(BundlePreviewSource.ReferencePainting, preview.Source);
        Assert.Equal((255, 0, 0, 255), At(preview.Picture, 0, 0));
        Assert.Equal((0, 255, 0, 255), At(preview.Picture, 2, 2));
    }

    // The game has no face bundle of a painting without background ("_n"): its layout takes the skin's.
    [Fact]
    public void AVariantLayoutTakesTheSkinsFaceBundle()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string modPath = Path.Combine(directory.Path, ModDirectory);
        CreatePaintingWithFacePiece("painting/test_ship_n").Write(modPath);
        WriteFaceBundle(modPath, "paintingface/test_ship", ("1", TestPicture.Factory.Solid(2, 2, 0, 255, 0)));

        BundlePreview? preview = _creator.Create(PlanSingleMod(directory.Path).Files, TestContext.Current.CancellationToken);

        Assert.NotNull(preview);
        Assert.Equal((0, 255, 0, 255), At(preview.Picture, 2, 2));
    }

    // The censored painting ("_hx") has a face bundle of its own.
    [Fact]
    public void AVariantLayoutTakesItsOwnFaceBundleBeforeTheSkins()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string modPath = Path.Combine(directory.Path, ModDirectory);
        CreatePaintingWithFacePiece("painting/test_ship_hx").Write(modPath);
        WriteFaceBundle(modPath, "paintingface/test_ship", ("1", TestPicture.Factory.Solid(2, 2, 0, 0, 255)));
        WriteFaceBundle(modPath, "paintingface/test_ship_hx", ("1", TestPicture.Factory.Solid(2, 2, 0, 255, 0)));

        BundlePreview? preview = _creator.Create(PlanSingleMod(directory.Path).Files, TestContext.Current.CancellationToken);

        Assert.NotNull(preview);
        Assert.Equal((0, 255, 0, 255), At(preview.Picture, 2, 2));
    }

    // A layout of which the mod brings only the face bundle is no painting of the mod's.
    [Fact]
    public void AFaceBundleAloneDoesNotMakeAPainting()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string modPath = Path.Combine(directory.Path, ModDirectory);
        TestPaintingWriter painting = CreatePaintingWithFacePiece("painting/test_ship");
        IReadOnlyList<string> paths = painting.Write(modPath);
        File.Delete(paths[1]);
        WriteFaceBundle(modPath, "paintingface/test_ship", ("1", TestPicture.Factory.Solid(2, 2, 0, 255, 0)));
        WriteDockCard(modPath);

        BundlePreview? preview = _creator.Create(PlanSingleMod(directory.Path).Files, TestContext.Current.CancellationToken);

        Assert.NotNull(preview);
        Assert.Equal(BundlePreviewSource.DockCard, preview.Source);
    }

    [Fact]
    public void WithoutAFaceBundleTheFacePieceStaysOut()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string modPath = Path.Combine(directory.Path, ModDirectory);
        CreatePaintingWithFacePiece("painting/test_ship").Write(modPath);

        BundlePreview? preview = _creator.Create(PlanSingleMod(directory.Path).Files, TestContext.Current.CancellationToken);

        Assert.NotNull(preview);
        Assert.Equal(BundlePreviewSource.PresentLayers, preview.Source);
        Assert.Equal((255, 0, 0, 255), At(preview.Picture, 2, 2));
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

    // A red painting of 4 by 4 with a shown face piece in its middle, whose picture is in a face bundle the mod does not bring.
    private static TestPaintingWriter CreatePaintingWithFacePiece(string gamePath)
    {
        string name = gamePath[(gamePath.LastIndexOf('/') + 1)..];
        return new TestPaintingWriter
        {
            GamePath = gamePath,
            Width = 4,
            Height = 4,
            RootLayer = new TestPaintingLayer { Name = name, Rect = TestRect.Factory.Stretched(), Texture = TestPicture.Factory.Solid(4, 4, 255, 0, 0) },
            Layers =
            [
                new TestPaintingLayer
                {
                    Name = "face",
                    GamePath = $"paintingface/{name}",
                    Rect = TestRect.Factory.Centered(0, 0, 2, 2),
                    Texture = TestPicture.Factory.Solid(2, 2, 255, 0, 255),
                    HasMesh = false,
                    IsBundleWritten = false
                }
            ]
        };
    }

    private static void WriteFaceBundle(string modPath, string gamePath, params (string Name, TestPicture Picture)[] expressions) =>
        new TestFaceBundleWriter { GamePath = gamePath, Expressions = expressions }.Write(modPath);

    // The painting's layers in the mod, and its layout file among the reference files, under the AssetBundles directory as the desktop app downloads them.
    private static void WriteWithReferenceLayout(TestPaintingWriter painting, string modPath, string referenceDirectory)
    {
        IReadOnlyList<string> paths = painting.Write(modPath);
        string referencePath = CreateFilePath(Path.Combine(referenceDirectory, AzurLaneFileConstants.AssetBundlesDirectory), painting.GamePath);
        File.Move(paths[0], referencePath);
    }

    // The painting's layers in the mod without its layout file, as modded game files bring them.
    private static void WriteLayersOnly(TestPaintingWriter painting, string modPath)
    {
        IReadOnlyList<string> paths = painting.Write(modPath);
        File.Delete(paths[0]);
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
