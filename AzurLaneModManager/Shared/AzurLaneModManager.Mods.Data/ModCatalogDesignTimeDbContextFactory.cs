using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AzurLaneModManager.Mods.Data;

/// <summary>
/// The context "dotnet ef migrations add" builds the catalog's model with; the apps never use it.
/// Adding a migration only compares the model with the last one, so the file it names is never opened.
/// </summary>
internal sealed class ModCatalogDesignTimeDbContextFactory : IDesignTimeDbContextFactory<ModCatalogDbContext>
{
    public ModCatalogDbContext CreateDbContext(string[] args) =>
        new ModCatalogDbContext(new DbContextOptionsBuilder<ModCatalogDbContext>().UseSqlite("Data Source=design-time.db").Options);
}
