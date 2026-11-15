using Microsoft.EntityFrameworkCore;

namespace AzurLaneModManager.Characters.Data;

/// <summary>
/// The character catalog database: the game's characters that are not ships, with their paintings and outfits, and which version of the character data they are.
/// Maps the models in Characters to SQLite tables; each entity's mapping is in its own class in the Configurations directory.
/// </summary>
public class CharacterCatalogDbContext : DbContext
{
    public DbSet<Character> Characters => Set<Character>();

    public DbSet<CharacterPainting> CharacterPaintings => Set<CharacterPainting>();

    public DbSet<CharacterOutfit> CharacterOutfits => Set<CharacterOutfit>();

    internal DbSet<StoredDataVersion> DataVersions => Set<StoredDataVersion>();

    public CharacterCatalogDbContext(DbContextOptions<CharacterCatalogDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CharacterCatalogDbContext).Assembly);
}
