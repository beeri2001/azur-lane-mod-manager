using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AzurLaneModManager.Characters.Data.Configurations;

/// <summary>
/// How a <see cref="CharacterPainting"/> is stored: under its painting key, which no other painting has.
/// </summary>
internal sealed class CharacterPaintingConfiguration : IEntityTypeConfiguration<CharacterPainting>
{
    public void Configure(EntityTypeBuilder<CharacterPainting> painting) =>
        painting.HasKey(entity => entity.PaintingKey);
}
