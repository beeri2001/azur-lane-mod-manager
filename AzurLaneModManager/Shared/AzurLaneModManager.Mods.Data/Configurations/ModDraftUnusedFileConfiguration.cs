using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AzurLaneModManager.Mods.Data.Configurations;

/// <summary>
/// How a <see cref="ModDraftUnusedFile"/> is stored: whether it has arrived is told by its hash, so that is not a column.
/// </summary>
internal sealed class ModDraftUnusedFileConfiguration : IEntityTypeConfiguration<ModDraftUnusedFile>
{
    public void Configure(EntityTypeBuilder<ModDraftUnusedFile> draftUnusedFile)
    {
        draftUnusedFile.Ignore(entity => entity.IsReceived);
    }
}
