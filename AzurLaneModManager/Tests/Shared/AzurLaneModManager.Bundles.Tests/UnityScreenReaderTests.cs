using AzurLaneModManager.Bundles.Identity;
using AzurLaneModManager.Bundles.Paintings;
using AzurLaneModManager.Bundles.Pictures;
using AzurLaneModManager.Bundles.Screens;
using AzurLaneModManager.Tests.Support;
using AzurLaneModManager.Tests.Support.Bundles;

namespace AzurLaneModManager.Bundles.Tests;

/// <summary>
/// A screen of the game's UI, such as a faction loading screen: its prefab laid out on a screen of a given size, in the pose its single-frame clip sets, without
///  the frames of its timed clips (user, 2026-12-09).
/// </summary>
public sealed class UnityScreenReaderTests
{
    private const float ScreenWidth = 8;
    private const float ScreenHeight = 4;

    private static readonly byte[] Red = [255, 0, 0, 255];
    private static readonly byte[] Blue = [0, 0, 255, 255];
    private static readonly byte[] Green = [0, 255, 0, 255];

    private readonly UnityScreenReader _reader = new UnityScreenReader(new UnityBundleSignatureChecker());
    private readonly UnityPaintingComposer _composer = new UnityPaintingComposer();

    // The background stretches over the screen; A (left) is the intro, which the pose hides; B (right) is the screen as it stays.
    [Fact]
    public void LaysOutTheScreenInItsPoseWithoutTheTimedClips()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string path = WriteScreen(directory.Path);

        UnityPainting? screen = _reader.Read(path, ScreenWidth, ScreenHeight);

        Assert.NotNull(screen);
        UnityPicture picture = _composer.Compose(screen);
        Assert.Equal((8, 4), (picture.Width, picture.Height));
        Assert.Equal(Red, ReadPixel(picture, 0, 0));
        Assert.Equal(Red, ReadPixel(picture, 2, 1));
        Assert.Equal(Green, ReadPixel(picture, 6, 1));
    }

    // The screen's Y counts up from its bottom, as Unity's does; the picture's first row is its top.
    [Fact]
    public void APositionUpwardsIsHigherOnTheScreen()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string path = WriteScreenWithImage(directory.Path, TestRect.Factory.Centered(0, 1, 2, 2), SolidSprite(Green));

        UnityPicture picture = _composer.Compose(_reader.Read(path, ScreenWidth, ScreenHeight)!);

        Assert.Equal(Green, ReadPixel(picture, 4, 0));
        Assert.Equal(Red, ReadPixel(picture, 4, 3));
    }

    // A half turn about X or about the view's axis (Z) turns the image upside down; one about Y only mirrors it sideways.
    [Theory]
    [InlineData(1, 0, 0, true)]
    [InlineData(0, 1, 0, false)]
    [InlineData(0, 0, 1, true)]
    public void AHalfTurnMirrorsTheImage(float rotationX, float rotationY, float rotationZ, bool isUpsideDown)
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestRect rect = new TestRect
        {
            AnchorMinX = 0,
            AnchorMinY = 0,
            AnchorMaxX = 1,
            AnchorMaxY = 1,
            Rotation = (rotationX, rotationY, rotationZ, 0)
        };
        TestObject texture = TestObject.Factory.Texture(160, "tex_loading_01_char", TestPicture.Factory.TopAndBottom(8, 4, (0, 255, 0, 255), (0, 0, 255, 255)));
        string path = WriteScreenWithImage(directory.Path, rect, [texture, TestObject.Factory.TrimmedSprite(161, "tex_loading_01_char", 160, 8, 4, (0, 0, 8, 4), 0, 0)]);

        UnityPicture picture = _composer.Compose(_reader.Read(path, ScreenWidth, ScreenHeight)!);

        Assert.Equal(isUpsideDown ? Blue : Green, ReadPixel(picture, 4, 0));
        Assert.Equal(isUpsideDown ? Green : Blue, ReadPixel(picture, 4, 3));
    }

    // A sprite whose texture holds only part of it is drawn in that part's place, not stretched over the Image.
    [Fact]
    public void ATrimmedSpriteIsDrawnInItsPlace()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestObject texture = TestObject.Factory.Texture(160, "tex_loading_01_char", TestPicture.Factory.Solid(2, 2, 0, 255, 0));
        TestObject sprite = TestObject.Factory.TrimmedSprite(161, "tex_loading_01_char", 160, 8, 4, (0, 0, 2, 2), 6, 2);
        string path = WriteScreenWithImage(directory.Path, TestRect.Factory.Stretched(), [texture, sprite]);

        UnityPicture picture = _composer.Compose(_reader.Read(path, ScreenWidth, ScreenHeight)!);

        Assert.Equal(Green, ReadPixel(picture, 7, 0));
        Assert.Equal(Red, ReadPixel(picture, 1, 0));
        Assert.Equal(Red, ReadPixel(picture, 7, 3));
    }

    // A sprite packed into a sprite atlas has no texture of its own in the bundle: that Image is left out, the rest of the screen still shows.
    [Fact]
    public void AnImageWithoutATextureInTheBundleIsLeftOut()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string path = WriteScreenWithImage(directory.Path, TestRect.Factory.Stretched(), [TestObject.Factory.TrimmedSprite(161, "tex_loading_01_char", 0, 2, 2, (0, 0, 2, 2), 0, 0)]);

        UnityPainting? screen = _reader.Read(path, ScreenWidth, ScreenHeight);

        Assert.NotNull(screen);
        Assert.Equal(Red, ReadPixel(_composer.Compose(screen), 4, 2));
    }

    [Fact]
    public void AFileThatIsNotABundleIsNoScreen()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string path = Path.Combine(directory.Path, "loading_01");
        File.WriteAllText(path, "not a bundle");

        Assert.Null(_reader.Read(path, ScreenWidth, ScreenHeight));
    }

    [Fact]
    public void ABundleWithoutAPrefabIsNoScreen()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestBundleWriter bundle = new TestBundleWriter
        {
            GamePath = "newloading/loading_01",
            Objects = [TestObject.Factory.Texture(2, "tex_loading_01_bg", TestPicture.Factory.Solid(2, 2, 255, 0, 0))]
        };
        string path = bundle.Write(Path.Combine(directory.Path, "loading_01"));

        Assert.Null(_reader.Read(path, ScreenWidth, ScreenHeight));
    }

    private static string WriteScreen(string directoryPath)
    {
        TestBundleWriter bundle = new TestBundleWriter
        {
            GamePath = "newloading/loading_01",
            Objects =
            [
                TestObject.Factory.GameObject(101, "Loading_01", true, [102, 103]),
                TestObject.Factory.RectTransform(102, 101, 0, [121, 131, 141], TestRect.Factory.Stretched()),
                TestObject.Factory.Animation(103, 101, [151, 150]),
                TestObject.Factory.GameObject(120, "bg", true, [121, 122]),
                TestObject.Factory.RectTransform(121, 120, 102, [], TestRect.Factory.Stretched()),
                TestObject.Factory.Image(122, 120, true, 0, 111, 0, 2, 2),
                TestObject.Factory.GameObject(130, "A", true, [131, 132, 133]),
                TestObject.Factory.RectTransform(131, 130, 102, [], TestRect.Factory.Centered(-2, 0, 2, 2)),
                TestObject.Factory.CanvasGroup(132, 130, 1),
                TestObject.Factory.Image(133, 130, true, 0, 113, 0, 2, 2),
                TestObject.Factory.GameObject(140, "B", true, [141, 142, 143]),
                TestObject.Factory.RectTransform(141, 140, 102, [], TestRect.Factory.Centered(2, 0, 2, 2)),
                TestObject.Factory.CanvasGroup(142, 140, 1),
                TestObject.Factory.Image(143, 140, true, 0, 115, 0, 2, 2),
                TestObject.Factory.Texture(110, "tex_loading_01_bg", TestPicture.Factory.Solid(2, 2, 255, 0, 0)),
                TestObject.Factory.Sprite(111, "tex_loading_01_bg", 110, 0, 0, 2, 2),
                TestObject.Factory.Texture(112, "intro", TestPicture.Factory.Solid(2, 2, 0, 0, 255)),
                TestObject.Factory.Sprite(113, "intro", 112, 0, 0, 2, 2),
                TestObject.Factory.Texture(114, "tex_loading_01_char", TestPicture.Factory.Solid(2, 2, 0, 255, 0)),
                TestObject.Factory.Sprite(115, "tex_loading_01_char", 114, 0, 0, 2, 2),
                TestObject.Factory.AnimationClip(150, "anim_loading_init", [("A", "m_Alpha", [(0, 0)])]),
                TestObject.Factory.AnimationClip(151, "anim_loading_inout", [("B", "m_Alpha", [(0, 0), (1, 1)])])
            ]
        };

        return bundle.Write(Path.Combine(directoryPath, "loading_01"));
    }

    // A screen with the red background (one texture pixel per screen unit, so the picture keeps the screen's size) and over it one Image in the given rect, showing the sprite 161 among the given objects.
    private static string WriteScreenWithImage(string directoryPath, TestRect imageRect, IReadOnlyList<TestObject> spriteObjects)
    {
        TestBundleWriter bundle = new TestBundleWriter
        {
            GamePath = "newloading/loading_01",
            Objects =
            [
                TestObject.Factory.GameObject(101, "Loading_01", true, [102]),
                TestObject.Factory.RectTransform(102, 101, 0, [121, 131], TestRect.Factory.Stretched()),
                TestObject.Factory.GameObject(120, "bg", true, [121, 122]),
                TestObject.Factory.RectTransform(121, 120, 102, [], TestRect.Factory.Stretched()),
                TestObject.Factory.Image(122, 120, true, 0, 111, 0, 2, 2),
                TestObject.Factory.GameObject(130, "char", true, [131, 132]),
                TestObject.Factory.RectTransform(131, 130, 102, [], imageRect),
                TestObject.Factory.Image(132, 130, true, 0, 161, 0, 2, 2),
                TestObject.Factory.Texture(110, "tex_loading_01_bg", TestPicture.Factory.Solid(8, 4, 255, 0, 0)),
                TestObject.Factory.TrimmedSprite(111, "tex_loading_01_bg", 110, 8, 4, (0, 0, 8, 4), 0, 0),
                .. spriteObjects
            ]
        };

        return bundle.Write(Path.Combine(directoryPath, "loading_01"));
    }

    // The sprite 161 over a texture of one colour.
    private static TestObject[] SolidSprite(byte[] color) =>
        [
            TestObject.Factory.Texture(160, "tex_loading_01_char", TestPicture.Factory.Solid(2, 2, color[0], color[1], color[2])),
            TestObject.Factory.TrimmedSprite(161, "tex_loading_01_char", 160, 2, 2, (0, 0, 2, 2), 0, 0)
        ];

    private static byte[] ReadPixel(UnityPicture picture, int x, int y)
    {
        int at = (y * picture.Width + x) * 4;
        return picture.Pixels[at..(at + 4)];
    }
}
