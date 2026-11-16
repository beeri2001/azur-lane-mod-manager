namespace AzurLaneModManager.Tests.Support.Bundles;

/// <summary>
/// One layer of a test painting: a GameObject of the painting's prefab with an Image, and the bundle (<see cref="BundleGamePath"/>) holding its texture, its sprite
///  and, unless <see cref="HasMesh"/> is false, its mesh.
/// </summary>
public sealed class TestPaintingLayer
{
    public required string Name { get; init; }

    /// <summary>
    /// The game path of the layer's bundle; "painting/" and the name with "_tex" by default.
    /// </summary>
    public string? GamePath { get; init; }

    public required TestRect Rect { get; init; }

    public required TestPicture Texture { get; init; }

    /// <summary>
    /// The sprite's raw size, which the mesh is in; the texture's size by default.
    /// </summary>
    public float? RawWidth { get; init; }

    public float? RawHeight { get; init; }

    /// <summary>
    /// The mesh's vertices (a position in the raw size and a UV each) and its triangles; a quad over the whole raw size showing the whole texture by default.
    /// Ignored without <see cref="HasMesh"/>.
    /// </summary>
    public IReadOnlyList<(float X, float Y, float U, float V)>? MeshVertices { get; init; }

    public IReadOnlyList<int>? MeshIndices { get; init; }

    public bool HasMesh { get; init; } = true;

    public bool IsActive { get; init; } = true;

    /// <summary>
    /// Whether the layer's texture data is in its bundle's resource part instead of in the texture object.
    /// </summary>
    public bool IsStreamed { get; init; }

    /// <summary>
    /// Whether the layer's bundle is written next to the painting; false leaves the painting naming a bundle the mod does not bring.
    /// </summary>
    public bool IsBundleWritten { get; init; } = true;

    public string BundleGamePath => GamePath ?? $"painting/{Name}_tex";

    public float SpriteRawWidth => RawWidth ?? Texture.Width;

    public float SpriteRawHeight => RawHeight ?? Texture.Height;
}
