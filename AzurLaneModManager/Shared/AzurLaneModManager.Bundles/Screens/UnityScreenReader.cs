using AssetsTools.NET;
using AssetsTools.NET.Extra;
using AzurLaneModManager.Bundles.Identity;
using AzurLaneModManager.Bundles.Paintings;
using AzurLaneModManager.Bundles.Pictures;

namespace AzurLaneModManager.Bundles.Screens;

/// <summary>
/// Reads a screen of the game's UI from its bundle, such as a faction loading screen: its prefab laid out as Unity's UI lays it out on a screen of a given size, as
///  layers for <see cref="UnityPaintingComposer"/>.
/// The screen is shown in the pose its single-frame clips set (the game's "init" clip, which hides the intro and shows the screen as it stays); the frames of its
///  timed clips are left out (user, 2026-12-09).
/// Shown are the enabled Images with a sprite in the same bundle, under active GameObjects, in the prefab's order, their alpha multiplied by the CanvasGroups
///  above them.
/// Images drawn only by a shader (no sprite) or from a texture outside the bundle are left out, and of a rotation only a half turn counts, as a mirror.
/// </summary>
public sealed class UnityScreenReader
{
    private const string PathSeparator = "/";

    // How close two keys' times must be for a clip to be a single pose.
    private const float PoseTimeTolerance = 0.0001f;

    // How close a rotation's parts must be to a half turn's (one axis 1, the rest 0) to count as one.
    private const float HalfTurnTolerance = 0.01f;

    private readonly UnityBundleSignatureChecker _signatureChecker;

    public UnityScreenReader(UnityBundleSignatureChecker signatureChecker)
    {
        _signatureChecker = signatureChecker;
    }

    /// <summary>
    /// The screen in the bundle at <paramref name="path"/>, laid out on a screen of <paramref name="screenWidth"/> by <paramref name="screenHeight"/>; null when the
    ///  file is not a bundle, holds no prefab, shows no Image, or cannot be read.
    /// Nothing is thrown for the file's content.
    /// </summary>
    public UnityPainting? Read(string path, float screenWidth, float screenHeight)
    {
        if (_signatureChecker.Check(path) != UnityBundleCheck.Bundle)
            return null;

        try
        {
            using UnityBundleFile bundle = UnityBundleFile.Factory.Open(path);
            (long PathId, AssetTypeValueField Fields) root = bundle.GetObjects(AssetClassID.RectTransform)
                .FirstOrDefault(transform => transform.Fields["m_Father"]["m_PathID"].AsLong == 0);
            if (root.Fields is null)
                return null;

            ScreenSpace screen = new ScreenSpace(new LocalRect(0, 0, screenWidth, screenHeight), 0, 0, 1, 1, 1);
            List<UnityPaintingLayer> layers = [];
            PlaceImages(bundle, root.PathId, screen, string.Empty, isRoot: true, new Dictionary<string, float>(), new Dictionary<long, UnityPicture>(), layers, []);

            return layers.Count == 0 ? null : new UnityPainting(screenWidth, screenHeight, layers);
        }
        // The library throws whatever its parsing runs into on a bundle that is cut short or changed by hand, and the file comes from the user: any failure means there is
        //  no screen to be had from it.
        catch (Exception)
        {
            return null;
        }
    }

    // The active GameObjects under a transform, depth first in the prefab's order, each enabled Image with a sprite as a layer.
    // The pose holds the values the single-frame clips set, by the GameObject's path from the root and the property's name ("animroot/A|m_Alpha").
    /// <exception cref="InvalidDataException">The transforms form a loop.</exception>
    private static void PlaceImages(
        UnityBundleFile bundle,
        long transformPathId,
        ScreenSpace parent,
        string parentPath,
        bool isRoot,
        Dictionary<string, float> pose,
        Dictionary<long, UnityPicture> textures,
        List<UnityPaintingLayer> layers,
        HashSet<long> placedPathIds)
    {
        if (!placedPathIds.Add(transformPathId))
            throw new InvalidDataException("The screen's transforms form a loop.");

        AssetTypeValueField transform = bundle.GetObject(transformPathId);
        long gameObjectPathId = transform["m_GameObject"]["m_PathID"].AsLong;
        List<long> childPathIds = ReadPathIds(transform["m_Children.Array"]);

        AssetTypeValueField gameObject = bundle.GetObject(gameObjectPathId);
        string name = gameObject["m_Name"].AsString;
        bool isActive = gameObject["m_IsActive"].AsBool;
        List<(AssetClassID Class, long PathId)> components = ReadComponents(bundle, gameObject);
        string path = isRoot ? string.Empty : parentPath.Length == 0 ? name : parentPath + PathSeparator + name;

        foreach ((AssetClassID componentClass, long componentPathId) in components)
        {
            if (componentClass == AssetClassID.Animation)
                AddPoses(bundle, componentPathId, path, pose);
        }

        if (!ReadFlag(pose, path, "m_IsActive", isActive))
            return;

        float alpha = parent.Alpha;
        foreach ((AssetClassID componentClass, long componentPathId) in components)
        {
            if (componentClass == AssetClassID.CanvasGroup)
                alpha *= ReadValue(pose, path, "m_Alpha", bundle.GetObject(componentPathId)["m_Alpha"].AsFloat);
        }

        ScreenSpace space = isRoot ? parent.WithAlpha(alpha) : LayOut(transform, path, parent, alpha, pose);
        foreach ((AssetClassID componentClass, long componentPathId) in components)
        {
            if (componentClass != AssetClassID.MonoBehaviour)
                continue;

            UnityPaintingLayer? layer = ReadImageLayer(bundle, componentPathId, name, path, space, pose, textures);
            if (layer is not null)
                layers.Add(layer);
        }

        foreach (long childPathId in childPathIds)
            PlaceImages(bundle, childPathId, space, path, isRoot: false, pose, textures, layers, placedPathIds);
    }

    private static List<(AssetClassID Class, long PathId)> ReadComponents(UnityBundleFile bundle, AssetTypeValueField gameObject)
    {
        IEnumerable<(AssetClassID Class, long PathId)> componentQuery =
            from componentPathId in ReadPathIds(gameObject["m_Component.Array"], "component")
            let componentClass = bundle.GetClass(componentPathId)
            where componentClass is AssetClassID.Animation or AssetClassID.CanvasGroup or AssetClassID.MonoBehaviour
            select (componentClass, componentPathId);

        return componentQuery.ToList();
    }

    // The ids of the objects in this file an array of pointers points at, or of the pointer each element holds under pointerName.
    private static List<long> ReadPathIds(AssetTypeValueField array, string? pointerName = null)
    {
        IEnumerable<long> pathIdQuery =
            from element in array.Children
            let pointer = pointerName is null ? element : element[pointerName]
            where pointer["m_FileID"].AsInt == 0
            where pointer["m_PathID"].AsLong != 0
            select pointer["m_PathID"].AsLong;

        return pathIdQuery.ToList();
    }

    // The values of the Animation's single-frame clips, by the path below the Animation's GameObject; a clip with keys at more than one time is left out.
    private static void AddPoses(UnityBundleFile bundle, long animationPathId, string animationPath, Dictionary<string, float> pose)
    {
        foreach (long clipPathId in ReadPathIds(bundle.GetObject(animationPathId)["m_Animations.Array"]))
        {
            List<(string Path, string Attribute, float Time, float Value)> keys = ReadKeys(bundle.GetObject(clipPathId));
            if (keys.Count == 0 || keys.Max(key => key.Time) - keys.Min(key => key.Time) > PoseTimeTolerance)
                continue;

            foreach ((string keyPath, string attribute, _, float value) in keys)
            {
                string fullPath = animationPath.Length == 0 ? keyPath : keyPath.Length == 0 ? animationPath : animationPath + PathSeparator + keyPath;
                pose[PoseKey(fullPath, attribute)] = value;
            }
        }
    }

    // Every key of the clip's float and scale curves, as a property of the GameObject at its path: a scale key as its x and y.
    private static List<(string Path, string Attribute, float Time, float Value)> ReadKeys(AssetTypeValueField clip)
    {
        List<(string Path, string Attribute, float Time, float Value)> keys = [];
        AssetTypeValueField floatCurves = clip["m_FloatCurves.Array"];
        if (!floatCurves.IsDummy)
        {
            foreach (AssetTypeValueField curve in floatCurves.Children)
            {
                foreach (AssetTypeValueField key in curve["curve"]["m_Curve.Array"].Children)
                    keys.Add((curve["path"].AsString, curve["attribute"].AsString, key["time"].AsFloat, key["value"].AsFloat));
            }
        }

        AssetTypeValueField scaleCurves = clip["m_ScaleCurves.Array"];
        if (!scaleCurves.IsDummy)
        {
            foreach (AssetTypeValueField curve in scaleCurves.Children)
            {
                foreach (AssetTypeValueField key in curve["curve"]["m_Curve.Array"].Children)
                {
                    keys.Add((curve["path"].AsString, "m_LocalScale.x", key["time"].AsFloat, key["value"]["x"].AsFloat));
                    keys.Add((curve["path"].AsString, "m_LocalScale.y", key["time"].AsFloat, key["value"]["y"].AsFloat));
                }
            }
        }

        return keys;
    }

    // Unity's UI layout in the parent's own units: the size is the anchors' share of the parent's rect plus the size delta; the pivot sits at the anchored position
    //  from the point between the anchors that the pivot names.
    // The transform's scale, and a half turn as a mirror, carry on to everything under it.
    private static ScreenSpace LayOut(AssetTypeValueField transform, string path, ScreenSpace parent, float alpha, Dictionary<string, float> pose)
    {
        float anchorMinX = ReadValue(pose, path, "m_AnchorMin.x", transform["m_AnchorMin"]["x"].AsFloat);
        float anchorMinY = ReadValue(pose, path, "m_AnchorMin.y", transform["m_AnchorMin"]["y"].AsFloat);
        float anchorMaxX = ReadValue(pose, path, "m_AnchorMax.x", transform["m_AnchorMax"]["x"].AsFloat);
        float anchorMaxY = ReadValue(pose, path, "m_AnchorMax.y", transform["m_AnchorMax"]["y"].AsFloat);
        float pivotX = ReadValue(pose, path, "m_Pivot.x", transform["m_Pivot"]["x"].AsFloat);
        float pivotY = ReadValue(pose, path, "m_Pivot.y", transform["m_Pivot"]["y"].AsFloat);
        float positionX = ReadValue(pose, path, "m_AnchoredPosition.x", transform["m_AnchoredPosition"]["x"].AsFloat);
        float positionY = ReadValue(pose, path, "m_AnchoredPosition.y", transform["m_AnchoredPosition"]["y"].AsFloat);
        float sizeX = ReadValue(pose, path, "m_SizeDelta.x", transform["m_SizeDelta"]["x"].AsFloat);
        float sizeY = ReadValue(pose, path, "m_SizeDelta.y", transform["m_SizeDelta"]["y"].AsFloat);
        (float turnX, float turnY) = ReadHalfTurn(transform["m_LocalRotation"]);
        float scaleX = ReadValue(pose, path, "m_LocalScale.x", transform["m_LocalScale"]["x"].AsFloat) * turnX;
        float scaleY = ReadValue(pose, path, "m_LocalScale.y", transform["m_LocalScale"]["y"].AsFloat) * turnY;

        LocalRect parentRect = parent.Rect;
        float width = (anchorMaxX - anchorMinX) * parentRect.Width + sizeX;
        float height = (anchorMaxY - anchorMinY) * parentRect.Height + sizeY;
        float pivotPositionX = parentRect.Left + (anchorMinX + (anchorMaxX - anchorMinX) * pivotX) * parentRect.Width + positionX;
        float pivotPositionY = parentRect.Bottom + (anchorMinY + (anchorMaxY - anchorMinY) * pivotY) * parentRect.Height + positionY;

        LocalRect rect = new LocalRect(-pivotX * width, -pivotY * height, width, height);
        return new ScreenSpace(
            rect,
            parent.OriginX + parent.ScaleX * pivotPositionX,
            parent.OriginY + parent.ScaleY * pivotPositionY,
            parent.ScaleX * scaleX,
            parent.ScaleY * scaleY,
            alpha);
    }

    // The mirror a half turn makes, as a factor per screen axis: about X it turns Y round, about Y it turns X round, about the view's axis (Z) both.
    // Any other rotation, and a missing one, counts as none.
    private static (float X, float Y) ReadHalfTurn(AssetTypeValueField rotation)
    {
        if (rotation.IsDummy || MathF.Abs(rotation["w"].AsFloat) > HalfTurnTolerance)
            return (1, 1);

        float x = MathF.Abs(rotation["x"].AsFloat);
        float y = MathF.Abs(rotation["y"].AsFloat);
        float z = MathF.Abs(rotation["z"].AsFloat);
        if (z >= 1 - HalfTurnTolerance)
            return (-1, -1);

        if (y >= 1 - HalfTurnTolerance)
            return (-1, 1);

        return x >= 1 - HalfTurnTolerance ? (1, -1) : (1, 1);
    }

    // The layer an enabled Image with a sprite in this bundle shows, in its rect on the screen, mirrored where the scale is negative; null for any other behaviour, and
    //  for an Image nothing of which shows (its alpha 0) or whose texture is not in this bundle (another file, or a sprite atlas).
    // A sprite whose texture holds only part of it (trimmed or tightly packed) is drawn in that part's place within the rect.
    private static UnityPaintingLayer? ReadImageLayer(
        UnityBundleFile bundle,
        long behaviourPathId,
        string name,
        string path,
        ScreenSpace space,
        Dictionary<string, float> pose,
        Dictionary<long, UnityPicture> textures)
    {
        AssetTypeValueField behaviour = bundle.GetObject(behaviourPathId);
        AssetTypeValueField spritePointer = behaviour["m_Sprite"];
        AssetTypeValueField enabled = behaviour["m_Enabled"];
        if (spritePointer.IsDummy || spritePointer["m_PathID"].AsLong == 0 || spritePointer["m_FileID"].AsInt != 0)
            return null;

        if (!ReadFlag(pose, path, "m_Enabled", enabled.IsDummy || enabled.AsByte != 0))
            return null;

        long spritePathId = spritePointer["m_PathID"].AsLong;
        AssetTypeValueField color = behaviour["m_Color"];
        UnityColor tint = new UnityColor(
            ReadValue(pose, path, "m_Color.r", color.IsDummy ? 1 : color["r"].AsFloat),
            ReadValue(pose, path, "m_Color.g", color.IsDummy ? 1 : color["g"].AsFloat),
            ReadValue(pose, path, "m_Color.b", color.IsDummy ? 1 : color["b"].AsFloat),
            ReadValue(pose, path, "m_Color.a", color.IsDummy ? 1 : color["a"].AsFloat) * space.Alpha);
        if (tint.Alpha <= 0)
            return null;

        AssetTypeValueField sprite = bundle.GetObject(spritePathId);
        AssetTypeValueField texturePointer = sprite["m_RD"]["texture"];
        long texturePathId = texturePointer["m_PathID"].AsLong;
        if (texturePointer["m_FileID"].AsInt != 0 || texturePathId == 0)
            return null;

        AssetTypeValueField fullRect = sprite["m_Rect"];
        AssetTypeValueField textureRect = sprite["m_RD"]["textureRect"];
        AssetTypeValueField spriteRect = textureRect.IsDummy ? fullRect : textureRect;
        SpriteRect part = new SpriteRect(spriteRect["x"].AsFloat, spriteRect["y"].AsFloat, spriteRect["width"].AsFloat, spriteRect["height"].AsFloat);
        if (part.Width <= 0 || part.Height <= 0)
            return null;

        if (!textures.TryGetValue(texturePathId, out UnityPicture? texture))
        {
            texture = bundle.ReadTexture(texturePathId);
            textures[texturePathId] = texture;
        }

        LocalRect rect = space.Rect;
        float left = space.OriginX + space.ScaleX * rect.Left;
        float bottom = space.OriginY + space.ScaleY * rect.Bottom;
        float width = space.ScaleX * rect.Width;
        float height = space.ScaleY * rect.Height;
        AssetTypeValueField partOffset = sprite["m_RD"]["textureRectOffset"];
        if (!textureRect.IsDummy && !partOffset.IsDummy && !fullRect.IsDummy && fullRect["width"].AsFloat > 0 && fullRect["height"].AsFloat > 0)
        {
            float fullWidth = fullRect["width"].AsFloat;
            float fullHeight = fullRect["height"].AsFloat;
            left += width * partOffset["x"].AsFloat / fullWidth;
            bottom += height * partOffset["y"].AsFloat / fullHeight;
            width *= part.Width / fullWidth;
            height *= part.Height / fullHeight;
        }

        bool isMirroredX = width < 0;
        bool isMirroredY = height < 0;
        (List<UnityMeshVertex> vertices, List<int> indices) = CreateSpriteQuad(part, texture, isMirroredX, isMirroredY);

        return new UnityPaintingLayer(
            name,
            isMirroredX ? left + width : left,
            isMirroredY ? bottom + height : bottom,
            MathF.Abs(width),
            MathF.Abs(height),
            part.Width,
            part.Height,
            texture,
            vertices,
            indices,
            tint);
    }

    // The sprite's part of the texture over its whole raw size, the other way round on a mirrored axis.
    private static (List<UnityMeshVertex> Vertices, List<int> Indices) CreateSpriteQuad(SpriteRect part, UnityPicture texture, bool isMirroredX, bool isMirroredY)
    {
        float left = part.X / texture.Width;
        float bottom = part.Y / texture.Height;
        float right = (part.X + part.Width) / texture.Width;
        float top = (part.Y + part.Height) / texture.Height;
        (float startU, float endU) = isMirroredX ? (right, left) : (left, right);
        (float startV, float endV) = isMirroredY ? (top, bottom) : (bottom, top);

        List<UnityMeshVertex> vertices =
        [
            new UnityMeshVertex(0, 0, startU, startV),
            new UnityMeshVertex(part.Width, 0, endU, startV),
            new UnityMeshVertex(part.Width, part.Height, endU, endV),
            new UnityMeshVertex(0, part.Height, startU, endV)
        ];

        return (vertices, [0, 1, 2, 0, 2, 3]);
    }

    private static float ReadValue(Dictionary<string, float> pose, string path, string attribute, float stored) =>
        pose.GetValueOrDefault(PoseKey(path, attribute), stored);

    private static bool ReadFlag(Dictionary<string, float> pose, string path, string attribute, bool stored) =>
        pose.TryGetValue(PoseKey(path, attribute), out float value) ? value > 0.5f : stored;

    private static string PoseKey(string path, string attribute) =>
        path + "|" + attribute;

    /// <summary>
    /// The part of its texture a sprite shows, in pixels from the texture's bottom-left corner.
    /// </summary>
    private sealed class SpriteRect
    {
        internal float X { get; }

        internal float Y { get; }

        internal float Width { get; }

        internal float Height { get; }

        internal SpriteRect(float x, float y, float width, float height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }
    }

    /// <summary>
    /// A rect in a transform's own units, its pivot at the origin.
    /// </summary>
    private sealed class LocalRect
    {
        internal float Left { get; }

        internal float Bottom { get; }

        internal float Width { get; }

        internal float Height { get; }

        internal LocalRect(float left, float bottom, float width, float height)
        {
            Left = left;
            Bottom = bottom;
            Width = width;
            Height = height;
        }
    }

    /// <summary>
    /// A transform's rect, where its origin lies on the screen (bottom-left origin) and how large its units are there, and the alpha its CanvasGroups leave.
    /// </summary>
    private sealed class ScreenSpace
    {
        internal LocalRect Rect { get; }

        internal float OriginX { get; }

        internal float OriginY { get; }

        internal float ScaleX { get; }

        internal float ScaleY { get; }

        internal float Alpha { get; }

        internal ScreenSpace(LocalRect rect, float originX, float originY, float scaleX, float scaleY, float alpha)
        {
            Rect = rect;
            OriginX = originX;
            OriginY = originY;
            ScaleX = scaleX;
            ScaleY = scaleY;
            Alpha = alpha;
        }

        internal ScreenSpace WithAlpha(float alpha) =>
            new ScreenSpace(Rect, OriginX, OriginY, ScaleX, ScaleY, alpha);
    }
}
