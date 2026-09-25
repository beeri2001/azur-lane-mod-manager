using AzurLaneModManager.Core.Mods;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AzurLaneModManager.Data.Configurations;

/// <summary>
/// How a <see cref="ModInstallState"/> is stored: one per mod, keyed by the mod's id.
/// </summary>
internal sealed class ModInstallStateConfiguration : IEntityTypeConfiguration<ModInstallState>
{
    public void Configure(EntityTypeBuilder<ModInstallState> installState)
    {
        installState.HasKey(state => state.ModId);
    }
}
