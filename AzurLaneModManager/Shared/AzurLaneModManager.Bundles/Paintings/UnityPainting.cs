namespace AzurLaneModManager.Bundles.Paintings;

/// <summary>
/// A painting as its bundle lays it out: its size (the root's rect, in the painting's units) and its layers, in the order
/// they are drawn, each over the ones before.
/// </summary>
public sealed class UnityPainting
{
    public float Width { get; }

    public float Height { get; }

    public IReadOnlyList<UnityPaintingLayer> Layers { get; }

    public UnityPainting(float width, float height, IReadOnlyList<UnityPaintingLayer> layers)
    {
        Width = width;
        Height = height;
        Layers = layers;
    }
}
