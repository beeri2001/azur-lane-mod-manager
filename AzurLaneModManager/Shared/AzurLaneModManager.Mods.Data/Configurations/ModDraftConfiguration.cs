using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AzurLaneModManager.Mods.Data.Configurations;

/// <summary>
/// How a <see cref="ModDraft"/> is stored: it owns its files and its unused files, and they go with it.
/// The preview's placement is a few columns of the draft's own row, as a mod's is.
/// </summary>
internal sealed class ModDraftConfiguration : IEntityTypeConfiguration<ModDraft>
{
    public void Configure(EntityTypeBuilder<ModDraft> draft)
    {
        draft.ComplexProperty(entity => entity.PreviewPlacement);

        draft.HasMany(entity => entity.Files)
            .WithOne()
            .HasForeignKey(file => file.ModId)
            .OnDelete(DeleteBehavior.Cascade);

        draft.HasMany(entity => entity.UnusedFiles)
            .WithOne()
            .HasForeignKey(file => file.ModId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
