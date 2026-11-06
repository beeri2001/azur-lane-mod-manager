using AzurLaneModManager.DesktopApp.Uploads;
using AzurLaneModManager.Importing.Models.Planning;
using Microsoft.EntityFrameworkCore;

namespace AzurLaneModManager.DesktopApp.Uploads.Data;

/// <summary>
/// The failed uploads' database on this PC.
/// Maps the failed uploads and their proposals to SQLite tables; the models themselves stay free of any database attributes, and each entity's mapping is in its
///  own class in the Configurations directory.
/// </summary>
public class FailedUploadDbContext : DbContext
{
    public DbSet<FailedUpload> FailedUploads => Set<FailedUpload>();

    public DbSet<ProposedMod> ProposedMods => Set<ProposedMod>();

    public DbSet<ProposedFile> ProposedFiles => Set<ProposedFile>();

    public FailedUploadDbContext(DbContextOptions<FailedUploadDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FailedUploadDbContext).Assembly);
}
