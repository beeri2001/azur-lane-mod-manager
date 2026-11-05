namespace AzurLaneModManager.Bundles.Paintings;

/// <summary>
/// A colour as Unity stores it, each part from 0 to 1; an Image's tint, white for none.
/// </summary>
public sealed class UnityColor
{
    public float Red { get; }

    public float Green { get; }

    public float Blue { get; }

    public float Alpha { get; }

    public UnityColor(float red, float green, float blue, float alpha)
    {
        Red = red;
        Green = green;
        Blue = blue;
        Alpha = alpha;
    }
}
