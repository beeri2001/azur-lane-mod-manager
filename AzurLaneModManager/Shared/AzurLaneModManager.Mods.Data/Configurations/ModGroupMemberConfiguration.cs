using AzurLaneModManager.Mods.Groups;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AzurLaneModManager.Mods.Data.Configurations;

/// <summary>
/// How a <see cref="ModGroupMember"/> is stored: one row per group and mod, which goes when the mod is removed from the catalog.
/// </summary>
internal sealed class ModGroupMemberConfiguration : IEntityTypeConfiguration<ModGroupMember>
{
    public void Configure(EntityTypeBuilder<ModGroupMember> member)
    {
        member.HasKey(entity => new { entity.GroupId, entity.ModId });

        member.HasOne<Mod>()
            .WithMany()
            .HasForeignKey(entity => entity.ModId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
