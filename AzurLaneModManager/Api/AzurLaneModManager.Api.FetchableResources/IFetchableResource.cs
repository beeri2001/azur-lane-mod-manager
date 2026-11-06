namespace AzurLaneModManager.Api.FetchableResources;

/// <summary>
/// One file of the repository's FetchableResources directory, and the feature that takes it in.
/// Register an implementation as an <see cref="IFetchableResource"/> service, and <see cref="FetchableResourceRefresher"/> fetches it with the others.
/// </summary>
public interface IFetchableResource
{
    /// <summary>
    /// The file's name in the directory, such as "ships.json".
    /// </summary>
    string FileName { get; }

    /// <summary>
    /// The version of the copy the resource holds, which the apps compare to know when to read it again; empty while it holds none.
    /// </summary>
    Task<string> GetVersionAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Take in a fetched copy of the file: read it, and store it when it is another version than the one held.
    /// </summary>
    /// <returns>Whether the copy was another version and is now stored.</returns>
    /// <exception cref="InvalidDataException">The content is not this resource.</exception>
    /// <exception cref="FetchableResourceTooNewException">The content is of a newer format than this build reads.</exception>
    Task<bool> ApplyAsync(Stream content, CancellationToken cancellationToken);
}
