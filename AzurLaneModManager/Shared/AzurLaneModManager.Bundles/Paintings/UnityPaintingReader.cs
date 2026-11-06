using AssetsTools.NET;
using AssetsTools.NET.Extra;
using AzurLaneModManager.Bundles.Identity;
using AzurLaneModManager.Bundles.Pictures;

namespace AzurLaneModManager.Bundles.Paintings;

/// <summary>
/// Reads a painting as the game shows it (<see cref="UnityPainting"/>).
/// A painting's bundle holds a prefab: a tree of GameObjects with RectTransforms, some with the game's Image component, whose sprite and mesh sit in a layer bundle
///  (a "_tex" bundle) that the painting names by CAB name.
/// Every active Image becomes a layer, placed as Unity's UI lays out its rect: from its parent's rect, its anchors, pivot, position, size and scale.
/// A layer bundle alone can be read too (<see cref="ReadLayer"/>).
/// </summary>
public sealed class UnityPaintingReader
{
    private const int SerializedFileFlag = 4;

    private readonly UnityBundleSignatureChecker _signatureChecker;

    public UnityPaintingReader(UnityBundleSignatureChecker signatureChecker)
    {
        _signatureChecker = signatureChecker;
    }

    /// <summary>
    /// The painting in the bundle at <paramref name="paintingPath"/>, its layers read from the bundles among <paramref name="bundlePaths"/> (a mod's files) that it names.
    /// Nothing is thrown for the files' content.
    /// </summary>
    public UnityPaintingReading Read(string paintingPath, IReadOnlyList<string> bundlePaths) =>
        ReadSafely(paintingPath, () => ReadPainting(paintingPath, bundlePaths));

    /// <summary>
    /// A layer bundle (a "_tex" bundle) alone, without the painting that places it: its largest sprite through its mesh, in the layer's raw size, which its mesh spans.
    /// Nothing is thrown for the file's content.
    /// </summary>
    public UnityPaintingReading ReadLayer(string layerPath) =>
        ReadSafely(layerPath, () => ReadLayerAlone(layerPath));

    private UnityPaintingReading ReadSafely(string path, Func<UnityPaintingReading> read)
    {
        UnityBundleCheck check = _signatureChecker.Check(path);
        if (check != UnityBundleCheck.Bundle)
            return UnityPaintingReading.Factory.NotRead(check == UnityBundleCheck.NotBundle ? UnityPaintingRead.NotBundle : UnityPaintingRead.Unreadable);

        try
        {
            return read();
        }
        // A file that ends too early is a damaged bundle, not one that could not be opened.
        catch (Exception exception) when (exception is (IOException and not EndOfStreamException) or UnauthorizedAccessException)
        {
            return UnityPaintingReading.Factory.NotRead(UnityPaintingRead.Unreadable);
        }
        // The library throws whatever its parsing runs into on a bundle that is cut short or changed by hand, and the file comes from the user: any other failure means
        //  the painting could not be read.
        catch (Exception)
        {
            return UnityPaintingReading.Factory.NotRead(UnityPaintingRead.Damaged);
        }
    }

    /// <exception cref="InvalidDataException">The painting points at something its bundles do not hold.</exception>
    private UnityPaintingReading ReadPainting(string paintingPath, IReadOnlyList<string> bundlePaths)
    {
        using UnityBundleFile painting = UnityBundleFile.Factory.Open(paintingPath);
        (long PathId, AssetTypeValueField Fields) root = painting.GetObjects(AssetClassID.RectTransform)
            .FirstOrDefault(transform => transform.Fields["m_Father"]["m_PathID"].AsLong == 0);
        if (root.Fields is null)
            return UnityPaintingReading.Factory.NotRead(UnityPaintingRead.NotPainting);

        float width = root.Fields["m_SizeDelta"]["x"].AsFloat;
        float height = root.Fields["m_SizeDelta"]["y"].AsFloat;
        List<PlacedImage> images = [];
        PlaceImages(painting, root.PathId, new PlacedRect(0, 0, width, height), isRoot: true, images, []);
        if (images.Count == 0)
            return UnityPaintingReading.Factory.NotRead(UnityPaintingRead.NotPainting);

        using LayerBundles layerBundles = new LayerBundles(painting, paintingPath, bundlePaths);
        List<UnityPaintingLayer> layers = [];
        foreach (PlacedImage image in images)
        {
            UnityPaintingLayer? layer = ReadImageLayer(painting, layerBundles, image);
            if (layer is null)
                return UnityPaintingReading.Factory.NotRead(UnityPaintingRead.LayerMissing);

            layers.Add(layer);
        }

        return UnityPaintingReading.Factory.Read(new UnityPainting(width, height, layers));
    }

    // The active GameObjects under a transform, depth first in the prefab's order, each Image with the rect it is laid out in.
    // The root's rect is the painting's; a plain Transform takes its parent's rect.
    // A transform met twice (a prefab changed by hand into a loop) would recurse without end.
    /// <exception cref="InvalidDataException">The transforms form a loop.</exception>
    private static void PlaceImages(UnityBundleFile painting, long transformPathId, PlacedRect parentRect, bool isRoot, List<PlacedImage> images, HashSet<long> placedPathIds)
    {
        if (!placedPathIds.Add(transformPathId))
            throw new InvalidDataException("The painting's transforms form a loop.");

        AssetTypeValueField transform = painting.GetObject(transformPathId);
        AssetTypeValueField gameObject = painting.GetObject(transform["m_GameObject"]["m_PathID"].AsLong);
        if (!gameObject["m_IsActive"].AsBool)
            return;

        bool isRectTransform = painting.GetClass(transformPathId) == AssetClassID.RectTransform;
        PlacedRect rect = isRoot || !isRectTransform ? parentRect : LayOut(transform, parentRect);

        foreach (AssetTypeValueField component in gameObject["m_Component.Array"].Children)
        {
            long componentPathId = component["component"]["m_PathID"].AsLong;
            if (painting.GetClass(componentPathId) != AssetClassID.MonoBehaviour)
                continue;

            AssetTypeValueField image = painting.GetObject(componentPathId);
            if (IsShownImage(image))
                images.Add(new PlacedImage(gameObject["m_Name"].AsString, rect, image));
        }

        foreach (AssetTypeValueField child in transform["m_Children.Array"].Children)
            PlaceImages(painting, child["m_PathID"].AsLong, rect, isRoot: false, images, placedPathIds);
    }

    // An Image that is enabled and has a sprite; other behaviours (buttons, scripts) have no sprite.
    private static bool IsShownImage(AssetTypeValueField behaviour)
    {
        AssetTypeValueField sprite = behaviour["m_Sprite"];
        AssetTypeValueField enabled = behaviour["m_Enabled"];

        return !sprite.IsDummy && sprite["m_PathID"].AsLong != 0 && (enabled.IsDummy || enabled.AsByte != 0);
    }

    // Unity's UI layout: the size is the anchors' share of the parent plus the size delta, scaled; the pivot sits at the anchored position from the point between the
    //  anchors that the pivot names.
    private static PlacedRect LayOut(AssetTypeValueField transform, PlacedRect parent)
    {
        float anchorMinX = transform["m_AnchorMin"]["x"].AsFloat;
        float anchorMinY = transform["m_AnchorMin"]["y"].AsFloat;
        float anchorMaxX = transform["m_AnchorMax"]["x"].AsFloat;
        float anchorMaxY = transform["m_AnchorMax"]["y"].AsFloat;
        float pivotX = transform["m_Pivot"]["x"].AsFloat;
        float pivotY = transform["m_Pivot"]["y"].AsFloat;
        float scaleX = transform["m_LocalScale"]["x"].AsFloat;
        float scaleY = transform["m_LocalScale"]["y"].AsFloat;

        float width = ((anchorMaxX - anchorMinX) * parent.Width + transform["m_SizeDelta"]["x"].AsFloat) * scaleX;
        float height = ((anchorMaxY - anchorMinY) * parent.Height + transform["m_SizeDelta"]["y"].AsFloat) * scaleY;
        float pivotPositionX = parent.Left + (anchorMinX + (anchorMaxX - anchorMinX) * pivotX) * parent.Width + transform["m_AnchoredPosition"]["x"].AsFloat;
        float pivotPositionY = parent.Bottom + (anchorMinY + (anchorMaxY - anchorMinY) * pivotY) * parent.Height + transform["m_AnchoredPosition"]["y"].AsFloat;

        return new PlacedRect(pivotPositionX - pivotX * width, pivotPositionY - pivotY * height, width, height);
    }

    /// <summary>
    /// The layer an Image shows, or null when a bundle it names is not among the files.
    /// </summary>
    /// <exception cref="InvalidDataException">It points at something its bundles do not hold.</exception>
    private static UnityPaintingLayer? ReadImageLayer(UnityBundleFile painting, LayerBundles layerBundles, PlacedImage image)
    {
        AssetTypeValueField spritePointer = image.Image["m_Sprite"];
        UnityBundleFile? spriteBundle = layerBundles.Find(painting.GetCabName(spritePointer["m_FileID"].AsInt));
        if (spriteBundle is null)
            return null;

        AssetTypeValueField sprite = spriteBundle.GetObject(spritePointer["m_PathID"].AsLong);
        AssetTypeValueField rawSize = image.Image["mRawSpriteSize"];
        AssetTypeValueField meshPointer = image.Image["mMesh"];
        AssetTypeValueField color = image.Image["m_Color"];
        bool hasMesh = !meshPointer.IsDummy && meshPointer["m_PathID"].AsLong != 0;
        UnityBundleFile? meshBundle = hasMesh ? layerBundles.Find(painting.GetCabName(meshPointer["m_FileID"].AsInt)) : null;
        if (hasMesh && meshBundle is null)
            return null;

        UnityPicture texture = ReadSpriteTexture(spriteBundle, sprite);
        float rawWidth = rawSize.IsDummy || rawSize["x"].AsFloat <= 0 ? sprite["m_Rect"]["width"].AsFloat : rawSize["x"].AsFloat;
        float rawHeight = rawSize.IsDummy || rawSize["y"].AsFloat <= 0 ? sprite["m_Rect"]["height"].AsFloat : rawSize["y"].AsFloat;
        (List<UnityMeshVertex> vertices, List<int> indices) = meshBundle is not null
            ? meshBundle.ReadMesh(meshPointer["m_PathID"].AsLong)
            : CreateSpriteQuad(sprite, texture, rawWidth, rawHeight);
        UnityColor tint = color.IsDummy
            ? new UnityColor(1, 1, 1, 1)
            : new UnityColor(color["r"].AsFloat, color["g"].AsFloat, color["b"].AsFloat, color["a"].AsFloat);

        PlacedRect rect = image.Rect;
        return new UnityPaintingLayer(image.Name, rect.Left, rect.Bottom, rect.Width, rect.Height, rawWidth, rawHeight, texture, vertices, indices, tint);
    }

    /// <exception cref="InvalidDataException">The bundle holds no sprite, or its sprite points at a texture elsewhere.</exception>
    private static UnityPaintingReading ReadLayerAlone(string layerPath)
    {
        using UnityBundleFile bundle = UnityBundleFile.Factory.Open(layerPath);
        IReadOnlyList<(long PathId, AssetTypeValueField Fields)> sprites = bundle.GetObjects(AssetClassID.Sprite);
        if (sprites.Count == 0)
            return UnityPaintingReading.Factory.NotRead(UnityPaintingRead.NotPainting);

        AssetTypeValueField sprite = sprites.MaxBy(candidate => candidate.Fields["m_Rect"]["width"].AsFloat * candidate.Fields["m_Rect"]["height"].AsFloat).Fields;
        UnityPicture texture = ReadSpriteTexture(bundle, sprite);
        IReadOnlyList<(long PathId, AssetTypeValueField Fields)> meshes = bundle.GetObjects(AssetClassID.Mesh);

        List<UnityMeshVertex> vertices;
        List<int> indices;
        float rawWidth;
        float rawHeight;
        if (meshes.Count > 0)
        {
            (vertices, indices) = bundle.ReadMesh(meshes[0].PathId);
            rawWidth = vertices.Max(vertex => vertex.X);
            rawHeight = vertices.Max(vertex => vertex.Y);
        }
        else
        {
            rawWidth = sprite["m_Rect"]["width"].AsFloat;
            rawHeight = sprite["m_Rect"]["height"].AsFloat;
            (vertices, indices) = CreateSpriteQuad(sprite, texture, rawWidth, rawHeight);
        }

        string name = sprite["m_Name"].IsDummy ? Path.GetFileName(layerPath) : sprite["m_Name"].AsString;
        UnityPaintingLayer layer = new UnityPaintingLayer(name, 0, 0, rawWidth, rawHeight, rawWidth, rawHeight, texture, vertices, indices, new UnityColor(1, 1, 1, 1));
        return UnityPaintingReading.Factory.Read(new UnityPainting(rawWidth, rawHeight, [layer]));
    }

    /// <exception cref="InvalidDataException">The sprite's texture is in another file.</exception>
    private static UnityPicture ReadSpriteTexture(UnityBundleFile bundle, AssetTypeValueField sprite)
    {
        AssetTypeValueField texturePointer = sprite["m_RD"]["texture"];
        if (texturePointer["m_FileID"].AsInt != 0)
            throw new InvalidDataException("The sprite's texture is in another file.");

        return bundle.ReadTexture(texturePointer["m_PathID"].AsLong);
    }

    // Without a mesh, the sprite's part of the texture covers the whole raw size.
    private static (List<UnityMeshVertex> Vertices, List<int> Indices) CreateSpriteQuad(AssetTypeValueField sprite, UnityPicture texture, float rawWidth, float rawHeight)
    {
        AssetTypeValueField rect = sprite["m_Rect"];
        float left = rect["x"].AsFloat / texture.Width;
        float bottom = rect["y"].AsFloat / texture.Height;
        float right = (rect["x"].AsFloat + rect["width"].AsFloat) / texture.Width;
        float top = (rect["y"].AsFloat + rect["height"].AsFloat) / texture.Height;

        List<UnityMeshVertex> vertices =
        [
            new UnityMeshVertex(0, 0, left, bottom),
            new UnityMeshVertex(rawWidth, 0, right, bottom),
            new UnityMeshVertex(rawWidth, rawHeight, right, top),
            new UnityMeshVertex(0, rawHeight, left, top)
        ];

        return (vertices, [0, 1, 2, 0, 2, 3]);
    }

    /// <summary>
    /// A rect in the painting, with the origin at the painting's bottom-left corner.
    /// </summary>
    private sealed class PlacedRect
    {
        internal float Left { get; }

        internal float Bottom { get; }

        internal float Width { get; }

        internal float Height { get; }

        internal PlacedRect(float left, float bottom, float width, float height)
        {
            Left = left;
            Bottom = bottom;
            Width = width;
            Height = height;
        }
    }

    /// <summary>
    /// An Image of the painting and the rect its GameObject is laid out in.
    /// </summary>
    private sealed class PlacedImage
    {
        internal string Name { get; }

        internal PlacedRect Rect { get; }

        internal AssetTypeValueField Image { get; }

        internal PlacedImage(string name, PlacedRect rect, AssetTypeValueField image)
        {
            Name = name;
            Rect = rect;
            Image = image;
        }
    }

    /// <summary>
    /// The bundles a painting's layers may be in, by the CAB name of their Unity file: the painting's own, and those among the files given, each opened once when first
    ///  needed.
    /// Disposing it closes the ones it opened.
    /// </summary>
    private sealed class LayerBundles : IDisposable
    {
        private readonly UnityBundleFile _painting;
        private readonly Dictionary<string, string> _pathsByCabName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, UnityBundleFile> _opened = new Dictionary<string, UnityBundleFile>(StringComparer.OrdinalIgnoreCase);

        internal LayerBundles(UnityBundleFile painting, string paintingPath, IReadOnlyList<string> bundlePaths)
        {
            _painting = painting;

            foreach (string path in bundlePaths)
            {
                if (string.Equals(Path.GetFullPath(path), Path.GetFullPath(paintingPath), StringComparison.OrdinalIgnoreCase))
                    continue;

                string? cabName = ReadCabName(path);
                if (cabName is not null)
                    _pathsByCabName.TryAdd(cabName, path);
            }
        }

        public void Dispose()
        {
            foreach (UnityBundleFile bundle in _opened.Values)
                bundle.Dispose();
        }

        /// <summary>
        /// The bundle whose Unity file has this CAB name, or null when it is not among the files.
        /// </summary>
        /// <exception cref="IOException">Its file could not be opened.</exception>
        /// <exception cref="InvalidDataException">It holds no Unity file.</exception>
        internal UnityBundleFile? Find(string cabName)
        {
            if (string.Equals(cabName, _painting.CabName, StringComparison.OrdinalIgnoreCase))
                return _painting;

            if (_opened.TryGetValue(cabName, out UnityBundleFile? opened))
                return opened;

            if (!_pathsByCabName.TryGetValue(cabName, out string? path))
                return null;

            UnityBundleFile bundle = UnityBundleFile.Factory.Open(path);
            _opened[cabName] = bundle;
            return bundle;
        }

        // Only the bundle's header and file list are read; a file that is not a bundle has none.
        private static string? ReadCabName(string path)
        {
            try
            {
                using FileStream stream = File.OpenRead(path);
                using AssetsFileReader reader = new AssetsFileReader(stream);
                AssetBundleFile bundle = new AssetBundleFile();
                bundle.Read(reader);

                IEnumerable<string> query =
                    from info in bundle.BlockAndDirInfo.DirectoryInfos
                    where (info.Flags & SerializedFileFlag) != 0
                    select info.Name;

                return query.FirstOrDefault();
            }
            // Not a bundle, or not one that can be read: no layer is in it.
            catch (Exception)
            {
                return null;
            }
        }
    }
}
