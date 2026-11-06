using AzurLaneModManager.Databases;
using Microsoft.EntityFrameworkCore;

namespace AzurLaneModManager.Mods.Data;

/// <summary>
/// The catalog database itself (<see cref="DatabaseSchemas.ModCatalog"/>): hands out contexts and makes sure the database exists and has the right shape before the
///  first one is used.
/// <see cref="ModCatalogStore"/> (the mods) and <see cref="ModDraftStore"/> (the drafts) both work through this.
/// What a database of another version gets is set by <see cref="ModCatalogOptions"/>.
/// </summary>
public sealed class ModCatalogDatabase : SqliteDatabase<ModCatalogDbContext>
{
    public ModCatalogDatabase(IDbContextFactory<ModCatalogDbContext> dbContextFactory, ModCatalogOptions options)
        : base(dbContextFactory, DatabaseSchemas.ModCatalog, options.RecreateWhenSchemaChanges)
    {
    }
}
