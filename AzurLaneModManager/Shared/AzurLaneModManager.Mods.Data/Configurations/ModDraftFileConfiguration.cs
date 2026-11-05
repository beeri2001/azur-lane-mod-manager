using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AzurLaneModManager.Mods.Data.Configurations;

/// <summary>
/// How a <see cref="ModDraftFile"/> is stored: whether it has arrived is told by its hash, so that is not a column.
/// </summary>
internal sealed class ModDraftFileConfiguration : IEntityTypeConfiguration<ModDraftFile>
{
    public void Configure(EntityTypeBuilder<ModDraftFile> draftFile)
    {
        draftFile.Ignore(entity => entity.IsReceived);
    }
}
