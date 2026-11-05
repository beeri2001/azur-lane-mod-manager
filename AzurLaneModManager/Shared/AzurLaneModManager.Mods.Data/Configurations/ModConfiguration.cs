using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Install;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AzurLaneModManager.Mods.Data.Configurations;

/// <summary>
/// How a <see cref="Mod"/> is stored: it owns its files, its unused files and its install state, and they go with it.
/// The preview's placement is a few columns of the mod's own row.
/// </summary>
internal sealed class ModConfiguration : IEntityTypeConfiguration<Mod>
{
    public void Configure(EntityTypeBuilder<Mod> mod)
    {
        mod.ComplexProperty(entity => entity.PreviewPlacement);

        mod.HasMany(entity => entity.Files)
            .WithOne()
            .HasForeignKey(file => file.ModId)
            .OnDelete(DeleteBehavior.Cascade);

        mod.HasMany(entity => entity.UnusedFiles)
            .WithOne()
            .HasForeignKey(file => file.ModId)
            .OnDelete(DeleteBehavior.Cascade);

        mod.HasOne(entity => entity.InstallState)
            .WithOne()
            .HasForeignKey<ModInstallState>(state => state.ModId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
