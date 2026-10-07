using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Characters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AzurLaneModManager.Mods.Data.Configurations;

/// <summary>
/// How a <see cref="ModFile"/> is stored.
/// </summary>
internal sealed class ModFileConfiguration : IEntityTypeConfiguration<ModFile>
{
    public void Configure(EntityTypeBuilder<ModFile> modFile)
    {
        // A mod file may point at a known skin file; removing that reference data must not remove the mod's file.
        modFile.HasOne<SkinFile>()
            .WithMany()
            .HasForeignKey(file => file.SkinFileId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
