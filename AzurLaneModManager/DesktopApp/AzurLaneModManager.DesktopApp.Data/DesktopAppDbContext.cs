using AzurLaneModManager.DesktopApp.Uploads;
using AzurLaneModManager.Importing.Models.Planning;
using Microsoft.EntityFrameworkCore;

namespace AzurLaneModManager.DesktopApp.Data;

/// <summary>
/// The desktop app's own database on this PC. Maps the models of the desktop app's features to SQLite tables; the models
/// themselves stay free of any database attributes, and each entity's mapping is in its own class in the Configurations
/// directory.
/// </summary>
public class DesktopAppDbContext : DbContext
{
    public DbSet<FailedUpload> FailedUploads => Set<FailedUpload>();

    public DbSet<ProposedMod> ProposedMods => Set<ProposedMod>();

    public DbSet<ProposedFile> ProposedFiles => Set<ProposedFile>();

    public DesktopAppDbContext(DbContextOptions<DesktopAppDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DesktopAppDbContext).Assembly);
}
