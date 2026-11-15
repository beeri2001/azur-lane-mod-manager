using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AzurLaneModManager.Characters.Data.Configurations;

/// <summary>
/// How a <see cref="CharacterOutfit"/> is stored: under its painting key, which no other outfit has.
/// </summary>
internal sealed class CharacterOutfitConfiguration : IEntityTypeConfiguration<CharacterOutfit>
{
    public void Configure(EntityTypeBuilder<CharacterOutfit> outfit) =>
        outfit.HasKey(entity => entity.PaintingKey);
}
