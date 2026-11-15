using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AzurLaneModManager.Characters.Data.Configurations;

/// <summary>
/// How the <see cref="StoredDataVersion"/> is stored: its one row has a fixed id.
/// </summary>
internal sealed class StoredDataVersionConfiguration : IEntityTypeConfiguration<StoredDataVersion>
{
    public void Configure(EntityTypeBuilder<StoredDataVersion> storedDataVersion) =>
        storedDataVersion.Property(entity => entity.Id).ValueGeneratedNever();
}
