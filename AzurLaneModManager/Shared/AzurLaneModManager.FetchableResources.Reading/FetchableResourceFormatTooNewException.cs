namespace AzurLaneModManager.FetchableResources.Reading;

/// <summary>
/// A fetchable resource's file is of a newer format than this build reads (<see cref="FetchableResourceReader{TData}"/>).
/// </summary>
public sealed class FetchableResourceFormatTooNewException : Exception
{
    /// <summary>
    /// The format the file is of.
    /// </summary>
    public int Format { get; }

    /// <summary>
    /// The highest format this build reads of that file.
    /// </summary>
    public int HighestFormat { get; }

    public FetchableResourceFormatTooNewException(string dataName, int format, int highestFormat) : base($"The {dataName} is of format {format}, and this build reads up to format {highestFormat}.")
    {
        Format = format;
        HighestFormat = highestFormat;
    }
}
