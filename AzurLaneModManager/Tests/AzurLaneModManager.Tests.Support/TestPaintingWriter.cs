using System.Security.Cryptography;
using System.Text;

namespace AzurLaneModManager.Tests.Support;

/// <summary>
/// Writes a test painting as the game builds one: the painting's bundle (<see cref="GamePath"/>) with a prefab of
/// GameObjects and RectTransforms, the root <see cref="Width"/> by <see cref="Height"/>, an Image on the root
/// (<see cref="RootLayer"/>) and one per <see cref="Layers"/> under it (or under a group object stretched over the root,
/// with <see cref="HasGroup"/>); and one bundle per layer, which the painting names by CAB name.
/// </summary>
public sealed class TestPaintingWriter
{
    private const long RootGameObjectPathId = 2;
    private const long RootTransformPathId = 3;
    private const long RootImagePathId = 4;
    private const long GroupGameObjectPathId = 5;
    private const long GroupTransformPathId = 6;
    private const long FirstLayerPathId = 10;
    private const long TexturePathId = 2;
    private const long SpritePathId = 3;
    private const long MeshPathId = 4;

    public string GamePath { get; init; } = "painting/test_ship";

    public float Width { get; init; } = 100;

    public float Height { get; init; } = 100;

    public TestPaintingLayer? RootLayer { get; init; }

    public IReadOnlyList<TestPaintingLayer> Layers { get; init; } = [];

    public bool HasGroup { get; init; }

    /// <summary>
    /// Writes the painting and the layers' bundles under <paramref name="directory"/>, each at its game path, and returns
    /// the paths of the files written, the painting first.
    /// </summary>
    public IReadOnlyList<string> Write(string directory)
    {
        List<TestPaintingLayer> allLayers = RootLayer is null ? [.. Layers] : [RootLayer, .. Layers];

        IEnumerable<string> cabNameQuery =
            from layer in allLayers
            select CabNameOf(layer.BundleGamePath);

        List<string> layerCabNames = cabNameQuery.ToList();
        List<string> paths = [WritePainting(directory, allLayers, layerCabNames)];

        for (int index = 0; index < allLayers.Count; index++)
        {
            TestPaintingLayer layer = allLayers[index];
            if (layer.IsBundleWritten)
                paths.Add(WriteLayerBundle(directory, layer, layerCabNames[index]));
        }

        return paths;
    }

    /// <summary>
    /// A CAB name derived from a game path, the same for the same path.
    /// </summary>
    public static string CabNameOf(string gamePath) =>
        $"CAB-{Convert.ToHexStringLower(MD5.HashData(Encoding.UTF8.GetBytes(gamePath)))}";

    private string WritePainting(string directory, IReadOnlyList<TestPaintingLayer> allLayers, IReadOnlyList<string> layerCabNames)
    {
        List<TestObject> objects = [];
        List<long> rootComponents = [RootTransformPathId];
        List<long> rootChildren = [];
        List<long> layerTransforms = [];
        int firstChildLayer = RootLayer is null ? 0 : 1;

        if (RootLayer is not null)
        {
            rootComponents.Add(RootImagePathId);
            objects.Add(ImageOf(RootLayer, RootImagePathId, RootGameObjectPathId, 1));
        }

        for (int index = firstChildLayer; index < allLayers.Count; index++)
        {
            TestPaintingLayer layer = allLayers[index];
            long gameObjectPathId = FirstLayerPathId + index * 3;
            long transformPathId = gameObjectPathId + 1;
            long imagePathId = gameObjectPathId + 2;
            long fatherPathId = HasGroup ? GroupTransformPathId : RootTransformPathId;
            layerTransforms.Add(transformPathId);
            objects.Add(TestObject.Factory.GameObject(gameObjectPathId, layer.Name, layer.IsActive, [transformPathId, imagePathId]));
            objects.Add(TestObject.Factory.RectTransform(transformPathId, gameObjectPathId, fatherPathId, [], layer.Rect));
            objects.Add(ImageOf(layer, imagePathId, gameObjectPathId, index + 1));
        }

        if (HasGroup)
        {
            rootChildren.Add(GroupTransformPathId);
            objects.Add(TestObject.Factory.GameObject(GroupGameObjectPathId, "layers", true, [GroupTransformPathId]));
            objects.Add(TestObject.Factory.RectTransform(GroupTransformPathId, GroupGameObjectPathId, RootTransformPathId, layerTransforms, TestRect.Factory.Stretched()));
        }
        else
        {
            rootChildren.AddRange(layerTransforms);
        }

        string name = GamePath[(GamePath.LastIndexOf('/') + 1)..];
        objects.Add(TestObject.Factory.GameObject(RootGameObjectPathId, name, true, rootComponents));
        objects.Add(TestObject.Factory.RectTransform(RootTransformPathId, RootGameObjectPathId, 0, rootChildren, TestRect.Factory.Centered(0, 0, Width, Height)));

        // A bundle lists its dependencies in lower case.
        IEnumerable<string> dependencyQuery =
            from cabName in layerCabNames
            select cabName.ToLowerInvariant();

        List<string> dependencies = dependencyQuery.ToList();

        TestBundleWriter writer = new TestBundleWriter
        {
            GamePath = GamePath,
            CabName = CabNameOf(GamePath),
            ContainerPaths = [$"assets/painting/{name}.prefab"],
            Dependencies = dependencies,
            Objects = objects,
            Externals = layerCabNames
        };

        return writer.Write(PathOf(directory, GamePath));
    }

    private static TestObject ImageOf(TestPaintingLayer layer, long imagePathId, long gameObjectPathId, int fileId) =>
        TestObject.Factory.Image(imagePathId, gameObjectPathId, true, fileId, SpritePathId, layer.HasMesh ? MeshPathId : 0, layer.SpriteRawWidth, layer.SpriteRawHeight);

    private static string WriteLayerBundle(string directory, TestPaintingLayer layer, string cabName)
    {
        string streamedDataPath = $"archive:/{cabName}/{cabName}.resS";
        List<TestObject> objects =
        [
            TestObject.Factory.Texture(TexturePathId, layer.Name, layer.Texture, layer.IsStreamed ? streamedDataPath : null),
            TestObject.Factory.Sprite(SpritePathId, layer.Name, TexturePathId, 0, 0, layer.Texture.Width, layer.Texture.Height)
        ];

        if (layer.HasMesh)
        {
            IReadOnlyList<(float X, float Y, float U, float V)> vertices = layer.MeshVertices ??
                [(0, 0, 0, 0), (layer.SpriteRawWidth, 0, 1, 0), (layer.SpriteRawWidth, layer.SpriteRawHeight, 1, 1), (0, layer.SpriteRawHeight, 0, 1)];
            objects.Add(TestObject.Factory.Mesh(MeshPathId, layer.Name, vertices, layer.MeshIndices ?? [0, 1, 2, 0, 2, 3]));
        }

        TestBundleWriter writer = new TestBundleWriter
        {
            GamePath = layer.BundleGamePath,
            CabName = cabName,
            ContainerPaths = [$"assets/painting/{layer.Name}.png"],
            Dependencies = [],
            Objects = objects,
            StreamedData = layer.IsStreamed ? TestObject.Factory.FlipRows(layer.Texture) : null
        };

        return writer.Write(PathOf(directory, layer.BundleGamePath));
    }

    private static string PathOf(string directory, string gamePath)
    {
        string path = Path.Combine(directory, gamePath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        return path;
    }
}
