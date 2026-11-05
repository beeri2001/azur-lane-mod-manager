using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Install;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AzurLaneModManager.Mods.Data.Configurations;

/// <summary>
/// How an <see cref="InstalledModFile"/> is stored: one per game path of a mod's install.
/// </summary>
internal sealed class InstalledModFileConfiguration : IEntityTypeConfiguration<InstalledModFile>
{
    public void Configure(EntityTypeBuilder<InstalledModFile> installedFile) =>
        installedFile.HasKey(file => new { file.ModId, file.TargetPath });
}
