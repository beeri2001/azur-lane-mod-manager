using AzurLaneModManager.Core.Characters;
using AzurLaneModManager.Core.Mods;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AzurLaneModManager.Data;

/// <summary>
/// The mod catalog database, used by both the Api (the source of truth) and the phone (its local copy). Maps the
/// shared Core models to SQLite tables; the models themselves stay free of any database attributes.
/// </summary>
public class ModCatalogDbContext : DbContext
{
    public DbSet<Mod> Mods => Set<Mod>();

    public DbSet<ModFile> ModFiles => Set<ModFile>();

    public DbSet<ModInstallState> ModInstallStates => Set<ModInstallState>();

    public DbSet<Character> Characters => Set<Character>();

    public DbSet<CharacterSkin> CharacterSkins => Set<CharacterSkin>();

    public DbSet<SkinFile> SkinFiles => Set<SkinFile>();

    public ModCatalogDbContext(DbContextOptions<ModCatalogDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Mod>(ConfigureMod);
        modelBuilder.Entity<ModFile>(ConfigureModFile);
        modelBuilder.Entity<ModInstallState>(ConfigureModInstallState);
        modelBuilder.Entity<Character>(ConfigureCharacter);
        modelBuilder.Entity<CharacterSkin>(ConfigureCharacterSkin);
    }

    private static void ConfigureMod(EntityTypeBuilder<Mod> mod)
    {
        mod.HasMany(entity => entity.Files)
            .WithOne()
            .HasForeignKey(file => file.ModId)
            .OnDelete(DeleteBehavior.Cascade);

        mod.HasOne(entity => entity.InstallState)
            .WithOne()
            .HasForeignKey<ModInstallState>(state => state.ModId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureModFile(EntityTypeBuilder<ModFile> modFile)
    {
        // A mod file may point at a known skin file; removing that reference data must not remove the mod's file.
        modFile.HasOne<SkinFile>()
            .WithMany()
            .HasForeignKey(file => file.SkinFileId)
            .OnDelete(DeleteBehavior.SetNull);
    }

    private static void ConfigureModInstallState(EntityTypeBuilder<ModInstallState> installState)
    {
        installState.HasKey(state => state.ModId);
    }

    private static void ConfigureCharacter(EntityTypeBuilder<Character> character)
    {
        character.HasMany(entity => entity.Skins)
            .WithOne()
            .HasForeignKey(skin => skin.CharacterId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureCharacterSkin(EntityTypeBuilder<CharacterSkin> characterSkin)
    {
        characterSkin.HasMany(entity => entity.Files)
            .WithOne()
            .HasForeignKey(file => file.CharacterSkinId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
