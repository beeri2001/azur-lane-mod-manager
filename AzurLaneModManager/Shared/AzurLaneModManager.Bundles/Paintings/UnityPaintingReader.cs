using System.Globalization;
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
/// A painting can be read with only the layers that are there (<see cref="ReadPresentLayers"/>), and those counted first (<see cref="CountPresentLayers"/>).
/// The game lays the skin's face bundle ("paintingface/" and the painting's key) into a piece named "face"; given that bundle, a shown face piece whose own picture is
///  not among the files gets the bundle's lowest-numbered expression (user, 2026-12-09): a modded face bundle rebuilt under a new CAB name is not the one the layout names.
/// The face alone does not make a painting: one of its other layers must be among the files too.
/// A layer bundle alone can be read too (<see cref="ReadLayer"/>).
/// </summary>
public sealed class UnityPaintingReader
{
    private const int SerializedFileFlag = 4;
    private const string FacePieceName = "face";

    private readonly UnityBundleSignatureChecker _signatureChecker;

    public UnityPaintingReader(UnityBundleSignatureChecker signatureChecker)
    {
        _signatureChecker = signatureChecker;
    }

    /// <summary>
    /// The painting in the bundle at <paramref name="paintingPath"/>, its layers read from the bundles among <paramref name="bundlePaths"/> (a mod's files) that it names,
    ///  and its face piece from the face bundle at <paramref name="faceBundlePath"/> when its own picture is not among them.
    /// Nothing is thrown for the files' content.
    /// </summary>
    public UnityPaintingReading Read(string paintingPath, IReadOnlyList<string> bundlePaths, string? faceBundlePath = null) =>
        ReadSafely(paintingPath, () => ReadPainting(paintingPath, bundlePaths, faceBundlePath, leavesOutMissingLayers: false));

    /// <summary>
    /// The painting in the bundle at <paramref name="paintingPath"/> as <see cref="Read"/> reads it, but with only the layers whose bundles are among
    ///  <paramref name="bundlePaths"/>: a missing one is left out, where the others keep their place.
    /// For the game's own layout of a mod's layers, where the layers the mod does not change are the game's (user, 2026-12-01).
    /// <see cref="UnityPaintingRead.LayerMissing"/> when none of its layers is there.
    /// Nothing is thrown for the files' content.
    /// </summary>
    public UnityPaintingReading ReadPresentLayers(string paintingPath, IReadOnlyList<string> bundlePaths, string? faceBundlePath = null) =>
        ReadSafely(paintingPath, () => ReadPainting(paintingPath, bundlePaths, faceBundlePath, leavesOutMissingLayers: true));

    /// <summary>
    /// How many of the painting's layers at <paramref name="paintingPath"/> have their bundles among <paramref name="bundlePaths"/>, without decoding a picture, a face
    ///  piece that the face bundle at <paramref name="faceBundlePath"/> fills included; 0 for a file that is no painting or cannot be read.
    /// </summary>
    public int CountPresentLayers(string paintingPath, IReadOnlyList<string> bundlePaths, string? faceBundlePath = null)
    {
        if (_signatureChecker.Check(paintingPath) != UnityBundleCheck.Bundle)
            return 0;

        try
        {
            using UnityBundleFile painting = UnityBundleFile.Factory.Open(paintingPath);
            if (PlaceRootImages(painting) is not (_, List<PlacedImage> images))
                return 0;

            using LayerBundles layerBundles = new LayerBundles(painting, paintingPath, bundlePaths, faceBundlePath);

            int ownLayerCount = images.Count(image => IsAmongFiles(painting, layerBundles, image));
            int filledFaceCount = images.Count(image => !IsAmongFiles(painting, layerBundles, image) && IsFilledFacePiece(layerBundles, image));

            return ownLayerCount == 0 ? 0 : ownLayerCount + filledFaceCount;
        }
        // As for reading it: the file comes from the user, and whatever its parsing runs into means no layer can be counted.
        catch (Exception)
        {
            return 0;
        }
    }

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

    /// <exception cref="IOException">The face bundle could not be opened.</exception>
    /// <exception cref="InvalidDataException">The painting points at something its bundles do not hold.</exception>
    private UnityPaintingReading ReadPainting(string paintingPath, IReadOnlyList<string> bundlePaths, string? faceBundlePath, bool leavesOutMissingLayers)
    {
        using UnityBundleFile painting = UnityBundleFile.Factory.Open(paintingPath);
        (PlacedRect Rect, List<PlacedImage> Images)? placed = PlaceRootImages(painting);
        if (placed is not (PlacedRect paintingRect, List<PlacedImage> images))
            return UnityPaintingReading.Factory.NotRead(UnityPaintingRead.NotPainting);

        using LayerBundles layerBundles = new LayerBundles(painting, paintingPath, bundlePaths, faceBundlePath);
        List<UnityPaintingLayer> layers = [];
        int ownLayerCount = 0;
        foreach (PlacedImage image in images)
        {
            bool isFilledFace = !IsAmongFiles(painting, layerBundles, image) && IsFilledFacePiece(layerBundles, image);
            UnityPaintingLayer? layer = isFilledFace ? ReadFaceLayer(layerBundles, image) : ReadImageLayer(painting, layerBundles, image);
            if (layer is not null)
            {
                layers.Add(layer);
                if (!isFilledFace)
                    ownLayerCount++;
            }
            else if (!leavesOutMissingLayers)
            {
                return UnityPaintingReading.Factory.NotRead(UnityPaintingRead.LayerMissing);
            }
        }

        if (ownLayerCount == 0)
            return UnityPaintingReading.Factory.NotRead(UnityPaintingRead.LayerMissing);

        return UnityPaintingReading.Factory.Read(new UnityPainting(paintingRect.Width, paintingRect.Height, layers));
    }

    // The painting's rect (its root's size) and the active Images of its prefab, each placed in its rect; null when the bundle holds no prefab with a root, or no
    //  Image is shown.
    /// <exception cref="InvalidDataException">The transforms form a loop.</exception>
    private static (PlacedRect Rect, List<PlacedImage> Images)? PlaceRootImages(UnityBundleFile painting)
    {
        (long PathId, AssetTypeValueField Fields) root = painting.GetObjects(AssetClassID.RectTransform)
            .FirstOrDefault(transform => transform.Fields["m_Father"]["m_PathID"].AsLong == 0);
        if (root.Fields is null)
            return null;

        PlacedRect paintingRect = new PlacedRect(0, 0, root.Fields["m_SizeDelta"]["x"].AsFloat, root.Fields["m_SizeDelta"]["y"].AsFloat);
        List<PlacedImage> images = [];
        PlaceImages(painting, root.PathId, paintingRect, isRoot: true, images, []);

        return images.Count == 0 ? null : (paintingRect, images);
    }

    // Whether the bundles the Image's sprite and its mesh are in are among the files.
    private static bool IsAmongFiles(UnityBundleFile painting, LayerBundles layerBundles, PlacedImage image)
    {
        AssetTypeValueField meshPointer = image.Image["mMesh"];
        bool hasMesh = !meshPointer.IsDummy && meshPointer["m_PathID"].AsLong != 0;

        return layerBundles.Contains(painting.GetCabName(image.Image["m_Sprite"]["m_FileID"].AsInt))
            && (!hasMesh || layerBundles.Contains(painting.GetCabName(meshPointer["m_FileID"].AsInt)));
    }

    // A face piece (a shown one, as only those are placed), when there is a face bundle to fill it from in place of its own picture.
    private static bool IsFilledFacePiece(LayerBundles layerBundles, PlacedImage image) =>
        layerBundles.HasFaceBundle && string.Equals(image.Name, FacePieceName, StringComparison.Ordinal);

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

        PlacedRect rect = image.Rect;
        return new UnityPaintingLayer(image.Name, rect.Left, rect.Bottom, rect.Width, rect.Height, rawWidth, rawHeight, texture, vertices, indices, ReadTint(image));
    }

    private static UnityColor ReadTint(PlacedImage image)
    {
        AssetTypeValueField color = image.Image["m_Color"];
        return color.IsDummy
            ? new UnityColor(1, 1, 1, 1)
            : new UnityColor(color["r"].AsFloat, color["g"].AsFloat, color["b"].AsFloat, color["a"].AsFloat);
    }

    /// <summary>
    /// The face piece's layer with the face bundle's lowest-numbered expression (names that are no number after those that are, by text), stretched over the piece's
    ///  rect as the game does; null when the face bundle holds no sprite.
    /// </summary>
    /// <exception cref="IOException">The face bundle could not be opened.</exception>
    /// <exception cref="InvalidDataException">The face bundle holds no Unity file, or its sprite points at a texture elsewhere.</exception>
    private static UnityPaintingLayer? ReadFaceLayer(LayerBundles layerBundles, PlacedImage image)
    {
        UnityBundleFile faceBundle = layerBundles.OpenFaceBundle();
        IEnumerable<AssetTypeValueField> spriteQuery =
            from sprite in faceBundle.GetObjects(AssetClassID.Sprite)
            select sprite.Fields;

        List<AssetTypeValueField> sprites = spriteQuery.ToList();
        if (sprites.Count == 0)
            return null;

        sprites.Sort(CompareExpressions);
        AssetTypeValueField expression = sprites[0];
        UnityPicture texture = ReadSpriteTexture(faceBundle, expression);
        float rawWidth = expression["m_Rect"]["width"].AsFloat;
        float rawHeight = expression["m_Rect"]["height"].AsFloat;
        (List<UnityMeshVertex> vertices, List<int> indices) = CreateSpriteQuad(expression, texture, rawWidth, rawHeight);

        PlacedRect rect = image.Rect;
        return new UnityPaintingLayer(image.Name, rect.Left, rect.Bottom, rect.Width, rect.Height, rawWidth, rawHeight, texture, vertices, indices, ReadTint(image));
    }

    // Numbered expressions by number ("2" before "10"), then the others by name.
    private static int CompareExpressions(AssetTypeValueField first, AssetTypeValueField second)
    {
        string firstName = first["m_Name"].AsString;
        string secondName = second["m_Name"].AsString;
        bool isFirstNumbered = int.TryParse(firstName, NumberStyles.None, CultureInfo.InvariantCulture, out int firstNumber);
        bool isSecondNumbered = int.TryParse(secondName, NumberStyles.None, CultureInfo.InvariantCulture, out int secondNumber);
        if (isFirstNumbered && isSecondNumbered)
            return firstNumber.CompareTo(secondNumber);

        int byNumbering = isSecondNumbered.CompareTo(isFirstNumbered);
        return byNumbering != 0 ? byNumbering : string.CompareOrdinal(firstName, secondName);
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
    ///  needed; and the face bundle given for its face piece, if any.
    /// Disposing it closes the ones it opened.
    /// </summary>
    private sealed class LayerBundles : IDisposable
    {
        private readonly UnityBundleFile _painting;
        private readonly string? _faceBundlePath;
        private readonly Dictionary<string, string> _pathsByCabName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, UnityBundleFile> _opened = new Dictionary<string, UnityBundleFile>(StringComparer.OrdinalIgnoreCase);

        private UnityBundleFile? _faceBundle;

        internal bool HasFaceBundle => _faceBundlePath is not null;

        internal LayerBundles(UnityBundleFile painting, string paintingPath, IReadOnlyList<string> bundlePaths, string? faceBundlePath)
        {
            _painting = painting;
            _faceBundlePath = faceBundlePath;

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

            _faceBundle?.Dispose();
        }

        /// <summary>
        /// The face bundle, opened once.
        /// </summary>
        /// <exception cref="InvalidOperationException">No face bundle was given.</exception>
        /// <exception cref="IOException">Its file could not be opened.</exception>
        /// <exception cref="InvalidDataException">It holds no Unity file.</exception>
        internal UnityBundleFile OpenFaceBundle()
        {
            if (_faceBundlePath is null)
                throw new InvalidOperationException("No face bundle was given.");

            _faceBundle ??= UnityBundleFile.Factory.Open(_faceBundlePath);
            return _faceBundle;
        }

        /// <summary>
        /// Whether the bundle whose Unity file has this CAB name is among the files, without opening it.
        /// </summary>
        internal bool Contains(string cabName) =>
            _pathsByCabName.ContainsKey(cabName);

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
