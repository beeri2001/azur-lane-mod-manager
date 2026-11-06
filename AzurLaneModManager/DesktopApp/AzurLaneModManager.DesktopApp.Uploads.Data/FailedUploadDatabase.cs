using AzurLaneModManager.Databases;
using Microsoft.EntityFrameworkCore;

namespace AzurLaneModManager.DesktopApp.Uploads.Data;

/// <summary>
/// The failed uploads' database itself (<see cref="DatabaseSchemas.FailedUploads"/>): hands out contexts and makes sure the database exists and has the right shape
///  before the first one is used.
/// <see cref="FailedUploadStore"/> works through this.
/// A file of another build is migrated, so an update of the desktop app keeps the uploads it can continue.
/// </summary>
public sealed class FailedUploadDatabase : SqliteDatabase<FailedUploadDbContext>
{
    public FailedUploadDatabase(IDbContextFactory<FailedUploadDbContext> dbContextFactory)
        : base(dbContextFactory, DatabaseSchemas.FailedUploads, SchemaChangeHandling.Migrate)
    {
    }
}
