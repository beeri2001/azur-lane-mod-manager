using AzurLaneModManager.Mods;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AzurLaneModManager.Mods.Data.Configurations;

/// <summary>
/// How a <see cref="ModInstallState"/> is stored: one per mod, keyed by the mod's id.
/// </summary>
internal sealed class ModInstallStateConfiguration : IEntityTypeConfiguration<ModInstallState>
{
    public void Configure(EntityTypeBuilder<ModInstallState> installState) =>
        installState.HasKey(state => state.ModId);
}
