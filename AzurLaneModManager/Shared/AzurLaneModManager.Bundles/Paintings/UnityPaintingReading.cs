namespace AzurLaneModManager.Bundles.Paintings;

/// <summary>
/// The outcome of reading a painting (<see cref="UnityPaintingReader"/>).
/// </summary>
public sealed class UnityPaintingReading
{
    public UnityPaintingRead Result { get; }

    /// <summary>
    /// The painting; null unless <see cref="Result"/> is <see cref="UnityPaintingRead.Read"/>.
    /// </summary>
    public UnityPainting? Painting { get; }

    private UnityPaintingReading(UnityPaintingRead result, UnityPainting? painting)
    {
        Result = result;
        Painting = painting;
    }

    public static class Factory
    {
        public static UnityPaintingReading Read(UnityPainting painting) =>
            new UnityPaintingReading(UnityPaintingRead.Read, painting);

        public static UnityPaintingReading NotRead(UnityPaintingRead result) =>
            new UnityPaintingReading(result, null);
    }
}
