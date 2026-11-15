using AzurLaneModManager.Databases;
using Microsoft.EntityFrameworkCore;

namespace AzurLaneModManager.Characters.Data;

/// <summary>
/// The character catalog database itself (<see cref="DatabaseSchemas.CharacterCatalog"/>): hands out contexts and makes sure the database exists and has the right
///  shape before the first one is used.
/// A database of another version is started anew: the catalog is only a copy of character data that is kept elsewhere.
/// </summary>
public sealed class CharacterCatalogDatabase : SqliteDatabase<CharacterCatalogDbContext>
{
    public CharacterCatalogDatabase(IDbContextFactory<CharacterCatalogDbContext> dbContextFactory)
        : base(dbContextFactory, DatabaseSchemas.CharacterCatalog, SchemaChangeHandling.Recreate)
    {
    }
}
