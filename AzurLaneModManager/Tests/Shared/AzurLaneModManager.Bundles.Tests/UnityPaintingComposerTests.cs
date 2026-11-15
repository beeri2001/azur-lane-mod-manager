using AzurLaneModManager.Bundles.Paintings;
using AzurLaneModManager.Bundles.Pictures;
using AzurLaneModManager.Tests.Support.Bundles;

namespace AzurLaneModManager.Bundles.Tests;

/// <summary>
/// Puts a painting's layers together into one picture, as the game shows it: each layer's texture through its mesh, scaled into its rect, over the layers before it.
/// The picture is as large as the textures allow (user, 2026-10-22): its most detailed layer keeps one texture pixel per pixel.
/// The empty margins around what is drawn are left out.
/// </summary>
public sealed class UnityPaintingComposerTests
{
    private static readonly UnityColor White = new UnityColor(1, 1, 1, 1);

    private readonly UnityPaintingComposer _composer = new UnityPaintingComposer();

    [Fact]
    public void DrawsALayerIntoItsRectTheRightWayUp()
    {
        TestPicture texture = TestPicture.Factory.TopAndBottom(2, 2, (255, 0, 0, 255), (0, 0, 255, 255));
        UnityPainting painting = new UnityPainting(100, 100, [Layer(texture, 0, 0, 100, 100)]);

        UnityPicture picture = _composer.Compose(painting);

        Assert.Equal((2, 2), (picture.Width, picture.Height));
        Assert.Equal((255, 0, 0, 255), At(picture, 0, 0));
        Assert.Equal((0, 0, 255, 255), At(picture, 1, 1));
    }

    // The background is stretched over the painting from a small texture; the character is drawn one to one.
    [Fact]
    public void KeepsThePixelsOfTheMostDetailedLayer()
    {
        UnityPaintingLayer background = Layer(TestPicture.Factory.Solid(10, 10, 255, 0, 0), 0, 0, 100, 100);
        UnityPaintingLayer character = Layer(TestPicture.Factory.Solid(50, 50, 0, 255, 0), 25, 25, 50, 50);
        UnityPainting painting = new UnityPainting(100, 100, [background, character]);

        UnityPicture picture = _composer.Compose(painting);

        Assert.Equal((100, 100), (picture.Width, picture.Height));
        Assert.Equal((255, 0, 0, 255), At(picture, 5, 5));
        Assert.Equal((0, 255, 0, 255), At(picture, 50, 50));
    }

    [Fact]
    public void DrawsALaterLayerOverAnEarlierOne()
    {
        UnityPaintingLayer background = Layer(TestPicture.Factory.Solid(4, 2, 255, 0, 0), 0, 0, 4, 2);
        UnityPaintingLayer front = Layer(TestPicture.Factory.Solid(2, 2, 0, 255, 0), 2, 0, 2, 2);
        UnityPainting painting = new UnityPainting(4, 2, [background, front]);

        UnityPicture picture = _composer.Compose(painting);

        Assert.Equal((255, 0, 0, 255), At(picture, 0, 0));
        Assert.Equal((0, 255, 0, 255), At(picture, 3, 1));
    }

    // A packed texture shows only where its mesh's triangles are.
    [Fact]
    public void DrawsALayerOnlyWhereItsMeshIs()
    {
        UnityPaintingLayer background = Layer(TestPicture.Factory.Solid(4, 4, 0, 0, 255), 0, 0, 4, 4);
        TestPicture green = TestPicture.Factory.Solid(4, 4, 0, 255, 0);
        UnityPaintingLayer triangle = new UnityPaintingLayer(
            "triangle",
            0,
            0,
            4,
            4,
            4,
            4,
            new UnityPicture(green.Width, green.Height, green.Pixels),
            [new UnityMeshVertex(0, 0, 0, 0), new UnityMeshVertex(4, 0, 1, 0), new UnityMeshVertex(0, 4, 0, 1)],
            [0, 1, 2],
            White);
        UnityPainting painting = new UnityPainting(4, 4, [background, triangle]);

        UnityPicture picture = _composer.Compose(painting);

        Assert.Equal((0, 255, 0, 255), At(picture, 0, 3));
        Assert.Equal((0, 0, 255, 255), At(picture, 3, 0));
    }

    [Fact]
    public void BlendsAHalfTransparentLayerWithWhatIsBelow()
    {
        UnityPaintingLayer background = Layer(TestPicture.Factory.Solid(2, 2, 255, 0, 0), 0, 0, 2, 2);
        UnityPaintingLayer front = Layer(TestPicture.Factory.Solid(2, 2, 0, 255, 0), 0, 0, 2, 2, new UnityColor(1, 1, 1, 0.5f));
        UnityPainting painting = new UnityPainting(2, 2, [background, front]);

        UnityPicture picture = _composer.Compose(painting);

        (byte red, byte green, byte blue, byte alpha) = At(picture, 0, 0);
        Assert.InRange(red, 126, 129);
        Assert.InRange(green, 126, 129);
        Assert.Equal((0, 255), (blue, alpha));
    }

    // A painting's rect is much larger than what it shows.
    [Fact]
    public void LeavesOutTheEmptyMarginsAroundWhatIsDrawn()
    {
        UnityPaintingLayer layer = Layer(TestPicture.Factory.Solid(20, 10, 255, 0, 0), 40, 30, 20, 10);
        UnityPainting painting = new UnityPainting(100, 100, [layer]);

        UnityPicture picture = _composer.Compose(painting);

        Assert.Equal((20, 10), (picture.Width, picture.Height));
        Assert.All(Enumerable.Range(0, 20 * 10), index => Assert.Equal((255, 0, 0, 255), At(picture, index % 20, index / 20)));
    }

    // A quad over the layer's whole raw size (its texture's size) showing the whole texture.
    private static UnityPaintingLayer Layer(TestPicture texture, float left, float bottom, float width, float height, UnityColor? tint = null) =>
        new UnityPaintingLayer(
            "layer",
            left,
            bottom,
            width,
            height,
            texture.Width,
            texture.Height,
            new UnityPicture(texture.Width, texture.Height, texture.Pixels),
            [new UnityMeshVertex(0, 0, 0, 0), new UnityMeshVertex(texture.Width, 0, 1, 0), new UnityMeshVertex(texture.Width, texture.Height, 1, 1), new UnityMeshVertex(0, texture.Height, 0, 1)],
            [0, 1, 2, 0, 2, 3],
            tint ?? White);

    private static (byte Red, byte Green, byte Blue, byte Alpha) At(UnityPicture picture, int x, int y) =>
        new TestPicture(picture.Width, picture.Height, picture.Pixels).At(x, y);
}
