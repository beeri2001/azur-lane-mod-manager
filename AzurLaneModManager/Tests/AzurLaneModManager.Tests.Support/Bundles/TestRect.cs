namespace AzurLaneModManager.Tests.Support.Bundles;

/// <summary>
/// The layout of a RectTransform in a test painting, as Unity's UI stores it: its anchors in its parent's rect (0 to 1), its position from the anchors, its size
///  beyond them, its pivot, its scale and its rotation.
/// </summary>
public sealed class TestRect
{
    public float AnchorMinX { get; init; } = 0.5f;

    public float AnchorMinY { get; init; } = 0.5f;

    public float AnchorMaxX { get; init; } = 0.5f;

    public float AnchorMaxY { get; init; } = 0.5f;

    public float X { get; init; }

    public float Y { get; init; }

    public float Width { get; init; }

    public float Height { get; init; }

    public float PivotX { get; init; } = 0.5f;

    public float PivotY { get; init; } = 0.5f;

    public float Scale { get; init; } = 1;

    /// <summary>
    /// Its rotation as Unity stores it, a quaternion; none by default.
    /// </summary>
    public (float X, float Y, float Z, float W) Rotation { get; init; } = (0, 0, 0, 1);

    public static class Factory
    {
        /// <summary>
        /// A rect of <paramref name="width"/> by <paramref name="height"/>, anchored at its parent's middle, its pivot at <paramref name="x"/>, <paramref name="y"/> from
        ///  there.
        /// </summary>
        public static TestRect Centered(float x, float y, float width, float height, float pivotX = 0.5f, float pivotY = 0.5f) =>
            new TestRect { X = x, Y = y, Width = width, Height = height, PivotX = pivotX, PivotY = pivotY };

        /// <summary>
        /// A rect that covers its parent's rect, whatever its size.
        /// </summary>
        public static TestRect Stretched() =>
            new TestRect { AnchorMinX = 0, AnchorMinY = 0, AnchorMaxX = 1, AnchorMaxY = 1 };
    }
}
