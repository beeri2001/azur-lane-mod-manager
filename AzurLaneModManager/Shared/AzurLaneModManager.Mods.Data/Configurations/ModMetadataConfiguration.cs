using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AzurLaneModManager.Mods.Data.Configurations;

/// <summary>
/// <see cref="ModMetadata"/> is only the shared description of <see cref="Mod"/> and <see cref="ModDraft"/>. Each of them gets
/// a table of its own with all the columns (table per concrete type), and the base has no table and no set, so a query for
/// mods can never return a draft. The ids are always assigned by the code that creates the mod or the draft.
/// </summary>
internal sealed class ModMetadataConfiguration : IEntityTypeConfiguration<ModMetadata>
{
    public void Configure(EntityTypeBuilder<ModMetadata> metadata)
    {
        metadata.UseTpcMappingStrategy();

        metadata.Property(entity => entity.Id)
            .ValueGeneratedNever();
    }
}
