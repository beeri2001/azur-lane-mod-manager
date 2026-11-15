using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AzurLaneModManager.Characters.Data.Configurations;

/// <summary>
/// How a <see cref="Character"/> is stored: under the game's own id, with its paintings and outfits going with it.
/// </summary>
internal sealed class CharacterConfiguration : IEntityTypeConfiguration<Character>
{
    public void Configure(EntityTypeBuilder<Character> character)
    {
        character.Property(entity => entity.Id).ValueGeneratedNever();
        character.HasMany(entity => entity.Paintings)
            .WithOne()
            .HasForeignKey(painting => painting.CharacterId)
            .OnDelete(DeleteBehavior.Cascade);
        character.HasMany(entity => entity.Outfits)
            .WithOne()
            .HasForeignKey(outfit => outfit.CharacterId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
