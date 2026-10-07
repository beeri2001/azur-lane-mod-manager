using AzurLaneModManager.Mods;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AzurLaneModManager.Mods.Data.Configurations;

/// <summary>
/// How a <see cref="Mod"/> is stored: it owns its files and its install state, and they go with it.
/// </summary>
internal sealed class ModConfiguration : IEntityTypeConfiguration<Mod>
{
    public void Configure(EntityTypeBuilder<Mod> mod)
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
}
