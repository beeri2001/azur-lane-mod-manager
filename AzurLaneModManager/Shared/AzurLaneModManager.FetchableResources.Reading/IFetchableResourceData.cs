namespace AzurLaneModManager.FetchableResources.Reading;

/// <summary>
/// The data of a fetchable resource's file, as its reader returns it (<see cref="FetchableResourceReader{TData}"/>).
/// </summary>
public interface IFetchableResourceData
{
    /// <summary>
    /// The date and time the data was built, kept as long as the data does not change.
    /// </summary>
    string Version { get; }
}
