using AzurLaneModManager.Mods.Drafts;
using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods.Groups;
using AzurLaneModManager.Mods.Install;
using Microsoft.EntityFrameworkCore;

namespace AzurLaneModManager.Mods.Data;

/// <summary>
/// The mod catalog database, used by both the Api (the source of truth) and the phone (its local copy).
/// Maps the shared models in Mods to SQLite tables; the models themselves stay free of any database attributes, and each entity's mapping is in its own class in
///  the Configurations directory.
/// </summary>
public class ModCatalogDbContext : DbContext
{
    public DbSet<Mod> Mods => Set<Mod>();

    public DbSet<ModFile> ModFiles => Set<ModFile>();

    public DbSet<ModUnusedFile> ModUnusedFiles => Set<ModUnusedFile>();

    public DbSet<ModDraft> ModDrafts => Set<ModDraft>();

    public DbSet<ModDraftFile> ModDraftFiles => Set<ModDraftFile>();

    public DbSet<ModDraftUnusedFile> ModDraftUnusedFiles => Set<ModDraftUnusedFile>();

    public DbSet<ModInstallState> ModInstallStates => Set<ModInstallState>();

    public DbSet<InstalledModFile> InstalledModFiles => Set<InstalledModFile>();

    public DbSet<SentGameFile> SentGameFiles => Set<SentGameFile>();

    public DbSet<ModGroup> ModGroups => Set<ModGroup>();

    public DbSet<ModGroupMember> ModGroupMembers => Set<ModGroupMember>();

    public ModCatalogDbContext(DbContextOptions<ModCatalogDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ModCatalogDbContext).Assembly);
}
