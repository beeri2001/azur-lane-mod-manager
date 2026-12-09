using AzurLaneModManager.Bundles.Identity;
using AzurLaneModManager.Bundles.Paintings;
using AzurLaneModManager.Tests.Support.Bundles;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Bundles.Tests;

/// <summary>
/// A painting's bundle holds a prefab that lays out its layers; each layer's picture is in a bundle of its own, which the painting names by CAB name.
/// The reader finds those among the files it is given and places every layer as Unity's UI would (user, 2026-10-22: the whole painting as the preview of a mod without one).
/// </summary>
public sealed class UnityPaintingReaderTests
{
    private readonly UnityPaintingReader _reader = new UnityPaintingReader(new UnityBundleSignatureChecker());

    // The root's rect is the painting; a layer anchored at the root's middle sits at its anchored position from there, around its pivot.
    [Fact]
    public void PlacesEachLayerWhereThePrefabPutsIt()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestPicture rigging = TestPicture.Factory.Solid(4, 2, 255, 0, 0);
        TestPicture character = TestPicture.Factory.TopAndBottom(2, 4, (0, 255, 0, 255), (0, 0, 255, 255));
        TestPaintingWriter painting = new TestPaintingWriter
        {
            Width = 200,
            Height = 100,
            RootLayer = new TestPaintingLayer { Name = "test_ship", Rect = TestRect.Factory.Stretched(), Texture = rigging },
            Layers = [new TestPaintingLayer { Name = "test_ship_rw", Rect = TestRect.Factory.Centered(10, 5, 50, 80), Texture = character }]
        };
        IReadOnlyList<string> paths = painting.Write(directory.Path);

        UnityPaintingReading reading = _reader.Read(paths[0], paths);

        Assert.Equal(UnityPaintingRead.Read, reading.Result);
        UnityPainting read = reading.Painting!;
        Assert.Equal((200f, 100f), (read.Width, read.Height));
        Assert.Equal(["test_ship", "test_ship_rw"], read.Layers.Select(layer => layer.Name));
        AssertPlaced(read.Layers[0], 0, 0, 200, 100);
        AssertPlaced(read.Layers[1], 85, 15, 50, 80);
        Assert.Equal((4f, 2f), (read.Layers[0].RawWidth, read.Layers[0].RawHeight));
        Assert.Equal(rigging.Pixels, read.Layers[0].Texture.Pixels);
        Assert.Equal(character.Pixels, read.Layers[1].Texture.Pixels);
        Assert.Equal((2, 4), (read.Layers[1].Texture.Width, read.Layers[1].Texture.Height));
    }

    [Fact]
    public void PlacesALayerByItsPivotAndScale()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestRect rect = new TestRect { X = 10, Y = 10, Width = 20, Height = 10, PivotX = 0, PivotY = 0, Scale = 2 };
        TestPaintingWriter painting = new TestPaintingWriter
        {
            Width = 200,
            Height = 100,
            Layers = [new TestPaintingLayer { Name = "test_ship_rw", Rect = rect, Texture = TestPicture.Factory.Solid(2, 2, 0, 255, 0) }]
        };
        IReadOnlyList<string> paths = painting.Write(directory.Path);

        UnityPaintingReading reading = _reader.Read(paths[0], paths);

        AssertPlaced(Assert.Single(reading.Painting!.Layers), 110, 60, 40, 20);
    }

    // As one game painting does: its layers under an object that covers the root.
    [Fact]
    public void PlacesTheLayersOfAGroupStretchedOverTheRootInTheRootsRect()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestPaintingWriter painting = new TestPaintingWriter
        {
            Width = 200,
            Height = 100,
            HasGroup = true,
            Layers = [new TestPaintingLayer { Name = "test_ship_rw", Rect = TestRect.Factory.Centered(0, 0, 20, 20), Texture = TestPicture.Factory.Solid(2, 2, 0, 255, 0) }]
        };
        IReadOnlyList<string> paths = painting.Write(directory.Path);

        UnityPaintingReading reading = _reader.Read(paths[0], paths);

        AssertPlaced(Assert.Single(reading.Painting!.Layers), 90, 40, 20, 20);
    }

    // The face is laid over the painting only once the game chooses an expression.
    [Fact]
    public void LeavesOutALayerThatIsNotActive()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestPaintingWriter painting = new TestPaintingWriter
        {
            Layers =
            [
                new TestPaintingLayer { Name = "test_ship_rw", Rect = TestRect.Factory.Centered(0, 0, 20, 20), Texture = TestPicture.Factory.Solid(2, 2, 0, 255, 0) },
                new TestPaintingLayer { Name = "face", Rect = TestRect.Factory.Centered(0, 0, 5, 5), Texture = TestPicture.Factory.Solid(2, 2, 255, 255, 0), IsActive = false }
            ]
        };
        IReadOnlyList<string> paths = painting.Write(directory.Path);

        UnityPaintingReading reading = _reader.Read(paths[0], paths);

        Assert.Equal(["test_ship_rw"], reading.Painting!.Layers.Select(layer => layer.Name));
    }

    // The mesh's positions are in the sprite's raw size, its UVs in the (packed) texture.
    [Fact]
    public void ReadsEachLayersMesh()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestPaintingWriter painting = new TestPaintingWriter
        {
            Layers =
            [
                new TestPaintingLayer
                {
                    Name = "test_ship_rw",
                    Rect = TestRect.Factory.Centered(0, 0, 40, 40),
                    Texture = TestPicture.Factory.Solid(4, 4, 0, 255, 0),
                    RawWidth = 8,
                    RawHeight = 8,
                    MeshVertices = [(0, 0, 0, 0), (8, 0, 0.5f, 0), (0, 8, 0, 0.5f)],
                    MeshIndices = [0, 1, 2]
                }
            ]
        };
        IReadOnlyList<string> paths = painting.Write(directory.Path);

        UnityPaintingReading reading = _reader.Read(paths[0], paths);

        UnityPaintingLayer layer = Assert.Single(reading.Painting!.Layers);
        Assert.Equal((8f, 8f), (layer.RawWidth, layer.RawHeight));
        Assert.Equal([(0f, 0f, 0f, 0f), (8f, 0f, 0.5f, 0f), (0f, 8f, 0f, 0.5f)], layer.Vertices.Select(vertex => (vertex.X, vertex.Y, vertex.U, vertex.V)));
        Assert.Equal([0, 1, 2], layer.Indices);
    }

    // Without a mesh, the sprite's part of the texture covers the whole raw size.
    [Fact]
    public void ShowsTheSpriteOverTheWholeRawSizeOfALayerWithoutAMesh()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestPaintingWriter painting = new TestPaintingWriter
        {
            Layers = [new TestPaintingLayer { Name = "test_ship_bj", Rect = TestRect.Factory.Centered(0, 0, 40, 20), Texture = TestPicture.Factory.Solid(4, 2, 0, 0, 255), HasMesh = false }]
        };
        IReadOnlyList<string> paths = painting.Write(directory.Path);

        UnityPaintingReading reading = _reader.Read(paths[0], paths);

        UnityPaintingLayer layer = Assert.Single(reading.Painting!.Layers);
        Assert.Equal([(0f, 0f, 0f, 0f), (4f, 0f, 1f, 0f), (4f, 2f, 1f, 1f), (0f, 2f, 0f, 1f)], layer.Vertices.Select(vertex => (vertex.X, vertex.Y, vertex.U, vertex.V)));
        Assert.Equal([0, 1, 2, 0, 2, 3], layer.Indices);
    }

    // Large textures are kept in the bundle's resource part, as most of the game's are.
    [Fact]
    public void ReadsATextureFromTheBundlesResourcePart()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestPicture character = TestPicture.Factory.TopAndBottom(2, 2, (0, 255, 0, 255), (0, 0, 255, 255));
        TestPaintingWriter painting = new TestPaintingWriter
        {
            Layers = [new TestPaintingLayer { Name = "test_ship_rw", Rect = TestRect.Factory.Centered(0, 0, 20, 20), Texture = character, IsStreamed = true }]
        };
        IReadOnlyList<string> paths = painting.Write(directory.Path);

        UnityPaintingReading reading = _reader.Read(paths[0], paths);

        Assert.Equal(character.Pixels, Assert.Single(reading.Painting!.Layers).Texture.Pixels);
    }

    // A mod can bring a painting that relies on one of the game's own layer bundles: not drawn half.
    [Fact]
    public void APaintingWhoseLayerBundleIsNotAmongTheFilesIsMissingALayer()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestPaintingWriter painting = new TestPaintingWriter
        {
            RootLayer = new TestPaintingLayer { Name = "test_ship", Rect = TestRect.Factory.Stretched(), Texture = TestPicture.Factory.Solid(2, 2, 255, 0, 0) },
            Layers = [new TestPaintingLayer { Name = "test_ship_rw", Rect = TestRect.Factory.Centered(0, 0, 20, 20), Texture = TestPicture.Factory.Solid(2, 2, 0, 255, 0), IsBundleWritten = false }]
        };
        IReadOnlyList<string> paths = painting.Write(directory.Path);

        UnityPaintingReading reading = _reader.Read(paths[0], paths);

        Assert.Equal(UnityPaintingRead.LayerMissing, reading.Result);
        Assert.Null(reading.Painting);
    }

    // The game's own layout of modded layers, sent with them for the preview: the layers the mod does not change are the game's, and not there (user, 2026-12-01).
    [Fact]
    public void ReadsThePresentLayersOfAPaintingAndLeavesOutTheMissingOnes()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestPicture character = TestPicture.Factory.Solid(2, 2, 0, 255, 0);
        TestPaintingWriter painting = new TestPaintingWriter
        {
            Width = 200,
            Height = 100,
            RootLayer = new TestPaintingLayer { Name = "test_ship", Rect = TestRect.Factory.Stretched(), Texture = TestPicture.Factory.Solid(2, 2, 255, 0, 0), IsBundleWritten = false },
            Layers = [new TestPaintingLayer { Name = "test_ship_rw", Rect = TestRect.Factory.Centered(10, 5, 50, 80), Texture = character }]
        };
        IReadOnlyList<string> paths = painting.Write(directory.Path);

        UnityPaintingReading reading = _reader.ReadPresentLayers(paths[0], paths);

        Assert.Equal(UnityPaintingRead.Read, reading.Result);
        Assert.Equal((200f, 100f), (reading.Painting!.Width, reading.Painting.Height));
        UnityPaintingLayer layer = Assert.Single(reading.Painting.Layers);
        Assert.Equal("test_ship_rw", layer.Name);
        AssertPlaced(layer, 85, 15, 50, 80);
        Assert.Equal(character.Pixels, layer.Texture.Pixels);
    }

    [Fact]
    public void APaintingWithNoneOfItsLayersAmongTheFilesIsMissingALayerWhenItsPresentLayersAreRead()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestPaintingWriter painting = new TestPaintingWriter
        {
            Layers = [new TestPaintingLayer { Name = "test_ship_rw", Rect = TestRect.Factory.Centered(0, 0, 20, 20), Texture = TestPicture.Factory.Solid(2, 2, 0, 255, 0), IsBundleWritten = false }]
        };
        IReadOnlyList<string> paths = painting.Write(directory.Path);

        UnityPaintingReading reading = _reader.ReadPresentLayers(paths[0], paths);

        Assert.Equal(UnityPaintingRead.LayerMissing, reading.Result);
        Assert.Null(reading.Painting);
    }

    // Counted without decoding a picture, to choose among the layouts of a skin the one that has the most of a mod's layers.
    [Fact]
    public void CountsAPaintingsLayersThatAreAmongTheFiles()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestPaintingWriter painting = new TestPaintingWriter
        {
            RootLayer = new TestPaintingLayer { Name = "test_ship", Rect = TestRect.Factory.Stretched(), Texture = TestPicture.Factory.Solid(2, 2, 255, 0, 0), IsBundleWritten = false },
            Layers =
            [
                new TestPaintingLayer { Name = "test_ship_rw", Rect = TestRect.Factory.Centered(0, 0, 20, 20), Texture = TestPicture.Factory.Solid(2, 2, 0, 255, 0) },
                new TestPaintingLayer { Name = "test_ship_front", Rect = TestRect.Factory.Centered(0, 0, 5, 5), Texture = TestPicture.Factory.Solid(2, 2, 0, 0, 255) },
                new TestPaintingLayer { Name = "face", Rect = TestRect.Factory.Centered(0, 0, 5, 5), Texture = TestPicture.Factory.Solid(2, 2, 255, 255, 0), IsActive = false }
            ]
        };
        IReadOnlyList<string> paths = painting.Write(directory.Path);

        Assert.Equal(2, _reader.CountPresentLayers(paths[0], paths));
        Assert.Equal(1, _reader.CountPresentLayers(paths[0], [paths[0], paths[1]]));
        Assert.Equal(0, _reader.CountPresentLayers(paths[0], [paths[0]]));
    }

    // A modded face bundle rebuilt under a new CAB name is no longer the one the layout's face piece names, but the game loads it by its path (2026-12-09).
    // The lowest-numbered expression is laid into the piece, by number and not by text (user, 2026-12-09).
    [Fact]
    public void FillsAShownFacePieceWhosePictureIsNotAmongTheFilesWithTheFaceBundlesLowestExpression()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestPicture lowest = TestPicture.Factory.Solid(3, 3, 0, 255, 0);
        TestPaintingWriter painting = new TestPaintingWriter
        {
            Width = 200,
            Height = 100,
            RootLayer = new TestPaintingLayer { Name = "test_ship", Rect = TestRect.Factory.Stretched(), Texture = TestPicture.Factory.Solid(2, 2, 255, 0, 0) },
            Layers = [CreateFacePiece(TestRect.Factory.Centered(10, 5, 50, 80))]
        };
        IReadOnlyList<string> paths = painting.Write(directory.Path);
        string facePath = WriteFaceBundle(directory.Path, ("10", TestPicture.Factory.Solid(3, 3, 0, 0, 255)), ("2", lowest), ("3", TestPicture.Factory.Solid(3, 3, 255, 255, 255)));

        UnityPaintingReading reading = _reader.Read(paths[0], [.. paths, facePath], facePath);

        Assert.Equal(UnityPaintingRead.Read, reading.Result);
        Assert.Equal(["test_ship", "face"], reading.Painting!.Layers.Select(layer => layer.Name));
        UnityPaintingLayer face = reading.Painting.Layers[1];
        AssertPlaced(face, 85, 15, 50, 80);
        Assert.Equal((3f, 3f), (face.RawWidth, face.RawHeight));
        Assert.Equal(lowest.Pixels, face.Texture.Pixels);
    }

    [Fact]
    public void FillsAShownFacePieceWhenThePaintingsPresentLayersAreRead()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestPicture lowest = TestPicture.Factory.Solid(2, 2, 0, 0, 255);
        TestPaintingWriter painting = new TestPaintingWriter
        {
            RootLayer = new TestPaintingLayer { Name = "test_ship", Rect = TestRect.Factory.Stretched(), Texture = TestPicture.Factory.Solid(2, 2, 255, 0, 0), IsBundleWritten = false },
            Layers =
            [
                new TestPaintingLayer { Name = "test_ship_rw", Rect = TestRect.Factory.Centered(0, 0, 40, 40), Texture = TestPicture.Factory.Solid(2, 2, 0, 255, 0) },
                CreateFacePiece(TestRect.Factory.Centered(0, 0, 20, 20))
            ]
        };
        IReadOnlyList<string> paths = painting.Write(directory.Path);
        string facePath = WriteFaceBundle(directory.Path, ("1", TestPicture.Factory.Solid(2, 2, 0, 255, 0)), ("0", lowest));

        UnityPaintingReading reading = _reader.ReadPresentLayers(paths[0], [.. paths, facePath], facePath);

        Assert.Equal(UnityPaintingRead.Read, reading.Result);
        Assert.Equal(["test_ship_rw", "face"], reading.Painting!.Layers.Select(layer => layer.Name));
        Assert.Equal(lowest.Pixels, reading.Painting.Layers[1].Texture.Pixels);
    }

    // A layout that uses none of the mod's layers is no painting of the mod's, whatever face its face bundle would lay into it.
    [Fact]
    public void AFacePieceAloneDoesNotMakeAPainting()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestPaintingWriter painting = new TestPaintingWriter
        {
            RootLayer = new TestPaintingLayer { Name = "test_ship", Rect = TestRect.Factory.Stretched(), Texture = TestPicture.Factory.Solid(2, 2, 255, 0, 0), IsBundleWritten = false },
            Layers = [CreateFacePiece(TestRect.Factory.Centered(0, 0, 20, 20))]
        };
        IReadOnlyList<string> paths = painting.Write(directory.Path);
        string facePath = WriteFaceBundle(directory.Path, ("1", TestPicture.Factory.Solid(2, 2, 0, 255, 0)));

        Assert.Equal(UnityPaintingRead.LayerMissing, _reader.ReadPresentLayers(paths[0], [.. paths, facePath], facePath).Result);
        Assert.Equal(UnityPaintingRead.LayerMissing, _reader.Read(paths[0], [.. paths, facePath], facePath).Result);
        Assert.Equal(0, _reader.CountPresentLayers(paths[0], [.. paths, facePath], facePath));
    }

    // A switched-off face piece belongs to a painting with its face drawn in; the game only lays the changing expressions over it.
    [Fact]
    public void LeavesOutASwitchedOffFacePieceAlsoWithAFaceBundle()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestPaintingWriter painting = new TestPaintingWriter
        {
            RootLayer = new TestPaintingLayer { Name = "test_ship", Rect = TestRect.Factory.Stretched(), Texture = TestPicture.Factory.Solid(2, 2, 255, 0, 0) },
            Layers = [CreateFacePiece(TestRect.Factory.Centered(0, 0, 20, 20), isActive: false)]
        };
        IReadOnlyList<string> paths = painting.Write(directory.Path);
        string facePath = WriteFaceBundle(directory.Path, ("1", TestPicture.Factory.Solid(2, 2, 0, 255, 0)));

        UnityPaintingReading reading = _reader.Read(paths[0], [.. paths, facePath], facePath);

        Assert.Equal(["test_ship"], reading.Painting!.Layers.Select(layer => layer.Name));
    }

    // The face bundle is only for a picture that is missing: a face piece whose own picture is among the files shows that.
    [Fact]
    public void KeepsTheFacePiecesOwnPictureWhenItIsAmongTheFiles()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestPicture own = TestPicture.Factory.Solid(2, 2, 255, 255, 0);
        TestPaintingWriter painting = new TestPaintingWriter
        {
            Layers = [new TestPaintingLayer { Name = "face", Rect = TestRect.Factory.Centered(0, 0, 20, 20), Texture = own, HasMesh = false }]
        };
        IReadOnlyList<string> paths = painting.Write(directory.Path);
        string facePath = WriteFaceBundle(directory.Path, ("1", TestPicture.Factory.Solid(2, 2, 0, 255, 0)));

        UnityPaintingReading reading = _reader.Read(paths[0], [.. paths, facePath], facePath);

        Assert.Equal(own.Pixels, Assert.Single(reading.Painting!.Layers).Texture.Pixels);
    }

    [Fact]
    public void AShownFacePieceWhosePictureIsNotAmongTheFilesIsMissingWithoutAFaceBundle()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestPaintingWriter painting = new TestPaintingWriter
        {
            RootLayer = new TestPaintingLayer { Name = "test_ship", Rect = TestRect.Factory.Stretched(), Texture = TestPicture.Factory.Solid(2, 2, 255, 0, 0) },
            Layers = [CreateFacePiece(TestRect.Factory.Centered(0, 0, 20, 20))]
        };
        IReadOnlyList<string> paths = painting.Write(directory.Path);

        Assert.Equal(UnityPaintingRead.LayerMissing, _reader.Read(paths[0], paths).Result);
        Assert.Equal(["test_ship"], _reader.ReadPresentLayers(paths[0], paths).Painting!.Layers.Select(layer => layer.Name));
    }

    [Fact]
    public void CountsAFacePieceTheFaceBundleFillsAsPresent()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestPaintingWriter painting = new TestPaintingWriter
        {
            RootLayer = new TestPaintingLayer { Name = "test_ship", Rect = TestRect.Factory.Stretched(), Texture = TestPicture.Factory.Solid(2, 2, 255, 0, 0) },
            Layers = [CreateFacePiece(TestRect.Factory.Centered(0, 0, 20, 20))]
        };
        IReadOnlyList<string> paths = painting.Write(directory.Path);
        string facePath = WriteFaceBundle(directory.Path, ("1", TestPicture.Factory.Solid(2, 2, 0, 255, 0)));

        Assert.Equal(2, _reader.CountPresentLayers(paths[0], [.. paths, facePath], facePath));
        Assert.Equal(1, _reader.CountPresentLayers(paths[0], [.. paths, facePath]));
    }

    [Fact]
    public void AFileThatIsNotAPaintingHasNoLayersToCount()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string path = Path.Combine(directory.Path, "notes");
        File.WriteAllText(path, "not a bundle");

        Assert.Equal(0, _reader.CountPresentLayers(path, [path]));
    }

    [Fact]
    public void ALayersBundleIsNotAPainting()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestPaintingWriter painting = new TestPaintingWriter
        {
            Layers = [new TestPaintingLayer { Name = "test_ship_rw", Rect = TestRect.Factory.Centered(0, 0, 20, 20), Texture = TestPicture.Factory.Solid(2, 2, 0, 255, 0) }]
        };
        IReadOnlyList<string> paths = painting.Write(directory.Path);

        UnityPaintingReading reading = _reader.Read(paths[1], paths);

        Assert.Equal(UnityPaintingRead.NotPainting, reading.Result);
    }

    [Fact]
    public void AFileThatIsNotABundleIsNotRead()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string path = Path.Combine(directory.Path, "notes");
        File.WriteAllText(path, "not a bundle");

        UnityPaintingReading reading = _reader.Read(path, [path]);

        Assert.Equal(UnityPaintingRead.NotBundle, reading.Result);
    }

    [Fact]
    public void APaintingCutShortIsDamaged()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestPaintingWriter painting = new TestPaintingWriter
        {
            Layers = [new TestPaintingLayer { Name = "test_ship_rw", Rect = TestRect.Factory.Centered(0, 0, 20, 20), Texture = TestPicture.Factory.Solid(2, 2, 0, 255, 0) }]
        };
        IReadOnlyList<string> paths = painting.Write(directory.Path);
        byte[] contents = File.ReadAllBytes(paths[0]);
        File.WriteAllBytes(paths[0], contents[..(contents.Length / 2)]);

        UnityPaintingReading reading = _reader.Read(paths[0], paths);

        Assert.Equal(UnityPaintingRead.Damaged, reading.Result);
    }

    // A layer's bundle alone, without the painting that places it: drawn in its own raw size, which its mesh spans.
    [Fact]
    public void ReadsALayersBundleAloneInTheSizeItsMeshSpans()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        TestPicture character = TestPicture.Factory.Solid(4, 4, 0, 255, 0);
        TestPaintingWriter painting = new TestPaintingWriter
        {
            Layers = [new TestPaintingLayer { Name = "test_ship_rw", Rect = TestRect.Factory.Centered(0, 0, 20, 20), Texture = character, RawWidth = 10, RawHeight = 20 }]
        };
        IReadOnlyList<string> paths = painting.Write(directory.Path);

        UnityPaintingReading reading = _reader.ReadLayer(paths[1]);

        Assert.Equal(UnityPaintingRead.Read, reading.Result);
        Assert.Equal((10f, 20f), (reading.Painting!.Width, reading.Painting.Height));
        UnityPaintingLayer layer = Assert.Single(reading.Painting.Layers);
        AssertPlaced(layer, 0, 0, 10, 20);
        Assert.Equal(character.Pixels, layer.Texture.Pixels);
    }

    private static void AssertPlaced(UnityPaintingLayer layer, float left, float bottom, float width, float height) =>
        Assert.Equal((left, bottom, width, height), (layer.Left, layer.Bottom, layer.Width, layer.Height));

    // The layout's face piece, as the game lays it out: an Image without a mesh whose sprite is in the face bundle the layout was built with, which is not written.
    private static TestPaintingLayer CreateFacePiece(TestRect rect, bool isActive = true) =>
        new TestPaintingLayer
        {
            Name = "face",
            GamePath = "paintingface/test_ship",
            Rect = rect,
            Texture = TestPicture.Factory.Solid(2, 2, 255, 0, 255),
            HasMesh = false,
            IsActive = isActive,
            IsBundleWritten = false
        };

    // The modded face bundle of the test painting, rebuilt under a CAB name of its own.
    private static string WriteFaceBundle(string directory, params (string Name, TestPicture Picture)[] expressions) =>
        new TestFaceBundleWriter { GamePath = "paintingface/test_ship", Expressions = expressions }.Write(directory);
}
