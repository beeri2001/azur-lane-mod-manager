namespace AzurLaneModManager.Ships;

/// <summary>
/// The ship data is of a newer format than this build reads (<see cref="ShipDataReader.HighestFormat"/>).
/// </summary>
public sealed class ShipDataTooNewException : Exception
{
    /// <summary>
    /// The format the data is of.
    /// </summary>
    public int Format { get; }

    public ShipDataTooNewException(int format) : base($"The ship data is of format {format}, and this build reads up to format {ShipDataReader.HighestFormat}.")
    {
        Format = format;
    }
}
