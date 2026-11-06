using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AzurLaneModManager.DesktopApp.Uploads.Data;

/// <summary>
/// The context "dotnet ef migrations add" builds the failed uploads' model with; the desktop app never uses it.
/// Adding a migration only compares the model with the last one, so the file it names is never opened.
/// </summary>
internal sealed class FailedUploadDesignTimeDbContextFactory : IDesignTimeDbContextFactory<FailedUploadDbContext>
{
    public FailedUploadDbContext CreateDbContext(string[] args) =>
        new FailedUploadDbContext(new DbContextOptionsBuilder<FailedUploadDbContext>().UseSqlite("Data Source=design-time.db").Options);
}
