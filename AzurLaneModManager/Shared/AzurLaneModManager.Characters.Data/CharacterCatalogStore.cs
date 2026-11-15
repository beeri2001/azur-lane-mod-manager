using AzurLaneModManager.Characters.Fetching;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace AzurLaneModManager.Characters.Data;

/// <summary>
/// Reads the character catalog, and replaces it as a whole with another version of the character data.
/// The database is created on first use (see <see cref="CharacterCatalogDatabase"/>).
/// </summary>
public sealed class CharacterCatalogStore
{
    private readonly CharacterCatalogDatabase _database;

    public CharacterCatalogStore(CharacterCatalogDatabase database)
    {
        _database = database;
    }

    /// <summary>
    /// The version of the character data the catalog holds, without reading the characters: empty while it holds none.
    /// </summary>
    public async Task<string> GetVersionAsync(CancellationToken cancellationToken)
    {
        await using CharacterCatalogDbContext database = await _database.OpenAsync(cancellationToken);

        StoredDataVersion? storedVersion = await database.DataVersions.FindAsync([StoredDataVersion.OnlyId], cancellationToken);

        return storedVersion?.Version ?? string.Empty;
    }

    /// <summary>
    /// The character data the catalog holds: its version (empty while it holds none), and all characters ordered by id, with their paintings and outfits ordered by
    ///  painting key.
    /// It is read in one transaction, so it is never a mix of the data before and after a <see cref="ReplaceAsync"/>.
    /// </summary>
    public async Task<CharacterData> GetDataAsync(CancellationToken cancellationToken)
    {
        await using CharacterCatalogDbContext database = await _database.OpenAsync(cancellationToken);
        await using IDbContextTransaction transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        StoredDataVersion? storedVersion = await database.DataVersions.FindAsync([StoredDataVersion.OnlyId], cancellationToken);
        List<Character> characters = await QueryCharacters(database).ToListAsync(cancellationToken);

        return new CharacterData { Version = storedVersion?.Version ?? string.Empty, Characters = characters };
    }

    /// <summary>
    /// All characters ordered by id, with their paintings and outfits ordered by painting key.
    /// </summary>
    public async Task<IReadOnlyList<Character>> GetCharactersAsync(CancellationToken cancellationToken)
    {
        await using CharacterCatalogDbContext database = await _database.OpenAsync(cancellationToken);

        return await QueryCharacters(database).ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Replace everything the catalog holds with <paramref name="data"/>, in one transaction: a reader sees either the data before or this data, never a mix.
    /// </summary>
    public async Task ReplaceAsync(CharacterData data, CancellationToken cancellationToken)
    {
        await using CharacterCatalogDbContext database = await _database.OpenAsync(cancellationToken);
        await using IDbContextTransaction transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        await database.CharacterPaintings.ExecuteDeleteAsync(cancellationToken);
        await database.CharacterOutfits.ExecuteDeleteAsync(cancellationToken);
        await database.Characters.ExecuteDeleteAsync(cancellationToken);
        await database.DataVersions.ExecuteDeleteAsync(cancellationToken);

        database.Characters.AddRange(data.Characters);
        database.DataVersions.Add(new StoredDataVersion { Id = StoredDataVersion.OnlyId, Version = data.Version });
        await database.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    private static IQueryable<Character> QueryCharacters(CharacterCatalogDbContext database) =>
        from character in database.Characters
            .Include(entity => entity.Paintings.OrderBy(painting => painting.PaintingKey))
            .Include(entity => entity.Outfits.OrderBy(outfit => outfit.PaintingKey))
            .AsNoTracking()
        orderby character.Id
        select character;
}
