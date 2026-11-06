using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Install;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AzurLaneModManager.Mods.Data.Configurations;

/// <summary>
/// How a <see cref="ModInstallState"/> is stored: one per mod, keyed by the mod's id.
/// It owns the files its install wrote, and they go with it.
/// </summary>
internal sealed class ModInstallStateConfiguration : IEntityTypeConfiguration<ModInstallState>
{
    public void Configure(EntityTypeBuilder<ModInstallState> installState)
    {
        installState.HasKey(state => state.ModId);

        installState.HasMany(state => state.Files)
            .WithOne()
            .HasForeignKey(file => file.ModId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
