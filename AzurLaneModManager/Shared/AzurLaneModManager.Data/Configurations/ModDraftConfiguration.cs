using AzurLaneModManager.Core.Mods;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AzurLaneModManager.Data.Configurations;

/// <summary>
/// How a <see cref="ModDraft"/> is stored: it owns its files, and they go with it.
/// </summary>
internal sealed class ModDraftConfiguration : IEntityTypeConfiguration<ModDraft>
{
    public void Configure(EntityTypeBuilder<ModDraft> draft)
    {
        draft.HasMany(entity => entity.Files)
            .WithOne()
            .HasForeignKey(file => file.ModId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
