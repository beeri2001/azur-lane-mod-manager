namespace AzurLaneModManager.Bundles.Paintings;

/// <summary>
/// A corner of a layer's mesh: where it is in the layer's raw size (bottom-left origin), and which point of the texture it shows (from 0 to 1, from the texture's
///  bottom-left corner).
/// </summary>
public sealed class UnityMeshVertex
{
    public float X { get; }

    public float Y { get; }

    public float U { get; }

    public float V { get; }

    public UnityMeshVertex(float x, float y, float u, float v)
    {
        X = x;
        Y = y;
        U = u;
        V = v;
    }
}
