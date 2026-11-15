using AzurLaneModManager.Api.FetchableResources;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.Characters.Fetching;
using AzurLaneModManager.FetchableResources.Reading;
using AzurLaneModManager.Characters.Data;

namespace AzurLaneModManager.Api.Characters;

/// <summary>
/// The characters that are not ships the Api serves, from its character catalog, which holds the last character data fetched: the fetchable resource
///  "characters.json".
/// While the data cannot be fetched the catalog keeps what it holds; before the first fetch it is empty.
/// </summary>
public sealed class CharacterCatalogService : IFetchableResource
{
    private readonly CharacterCatalogStore _characterCatalogStore;
    private readonly CharacterDataReader _characterDataReader;

    public CharacterCatalogService(CharacterCatalogStore characterCatalogStore, CharacterDataReader characterDataReader)
    {
        _characterCatalogStore = characterCatalogStore;
        _characterDataReader = characterDataReader;
    }

    public string FileName => FetchableResourceNames.Characters;

    public Task<string> GetVersionAsync(CancellationToken cancellationToken) =>
        _characterCatalogStore.GetVersionAsync(cancellationToken);

    /// <summary>
    /// The character data the catalog holds: its version (empty before the first fetch), and every character with its paintings and outfits.
    /// </summary>
    public Task<CharacterData> GetAsync(CancellationToken cancellationToken) =>
        _characterCatalogStore.GetDataAsync(cancellationToken);

    /// <summary>
    /// Replace what the catalog holds with the fetched character data in <paramref name="content"/>, unless it holds that version already.
    /// </summary>
    /// <returns>Whether the data is now stored.</returns>
    /// <exception cref="InvalidDataException">The content is not character data.</exception>
    /// <exception cref="FetchableResourceTooNewException">The content is character data of a newer format than this build reads.</exception>
    public async Task<bool> ApplyAsync(Stream content, CancellationToken cancellationToken)
    {
        CharacterData data;
        try
        {
            data = await _characterDataReader.ReadAsync(content, cancellationToken);
        }
        catch (FetchableResourceFormatTooNewException exception)
        {
            throw new FetchableResourceTooNewException(FileName, exception);
        }

        if (await _characterCatalogStore.GetVersionAsync(cancellationToken) == data.Version)
            return false;

        await _characterCatalogStore.ReplaceAsync(data, cancellationToken);

        return true;
    }
}
