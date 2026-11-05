using AzurLaneModManager.Bundles.Pictures;

namespace AzurLaneModManager.Bundles.Paintings;

/// <summary>
/// One picture of a painting (<see cref="UnityPainting"/>): where it goes, in the painting's units with the origin at
/// the painting's bottom-left corner, and what it shows: its texture through its mesh, whose positions are in the
/// layer's raw size (<see cref="RawWidth"/> by <see cref="RawHeight"/>), stretched over the layer's rect.
/// </summary>
public sealed class UnityPaintingLayer
{
    /// <summary>
    /// The name of the painting's GameObject that shows it ("duyisibao_rw").
    /// </summary>
    public string Name { get; }

    public float Left { get; }

    public float Bottom { get; }

    public float Width { get; }

    public float Height { get; }

    public float RawWidth { get; }

    public float RawHeight { get; }

    public UnityPicture Texture { get; }

    public IReadOnlyList<UnityMeshVertex> Vertices { get; }

    /// <summary>
    /// The mesh's triangles, three indices into <see cref="Vertices"/> each.
    /// </summary>
    public IReadOnlyList<int> Indices { get; }

    public UnityColor Tint { get; }

    public UnityPaintingLayer(string name, float left, float bottom, float width, float height, float rawWidth, float rawHeight, UnityPicture texture, IReadOnlyList<UnityMeshVertex> vertices, IReadOnlyList<int> indices, UnityColor tint)
    {
        Name = name;
        Left = left;
        Bottom = bottom;
        Width = width;
        Height = height;
        RawWidth = rawWidth;
        RawHeight = rawHeight;
        Texture = texture;
        Vertices = vertices;
        Indices = indices;
        Tint = tint;
    }
}
