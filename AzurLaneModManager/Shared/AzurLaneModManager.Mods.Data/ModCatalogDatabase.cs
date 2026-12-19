using AzurLaneModManager.Databases;
using Microsoft.EntityFrameworkCore;

namespace AzurLaneModManager.Mods.Data;

/// <summary>
/// The catalog database itself (<see cref="DatabaseSchemas.ModCatalog"/>): hands out contexts and makes sure the database exists and has the right shape before the
///  first one is used.
/// <see cref="ModCatalogStore"/> (the mods), <see cref="ModDraftStore"/> (the drafts), <see cref="ModGroupStore"/> (the mod groups) and <see cref="SentGameFileStore"/>
///  (the game files the phone sent) all work through this.
/// A file of another build is migrated, on the Api (the source of truth) and on the phone, whose copy also holds the install state, which exists nowhere else.
/// </summary>
public sealed class ModCatalogDatabase : SqliteDatabase<ModCatalogDbContext>
{
    public ModCatalogDatabase(IDbContextFactory<ModCatalogDbContext> dbContextFactory)
        : base(dbContextFactory, DatabaseSchemas.ModCatalog, SchemaChangeHandling.Migrate)
    {
    }
}
