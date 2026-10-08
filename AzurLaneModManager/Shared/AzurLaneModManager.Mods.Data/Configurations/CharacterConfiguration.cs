using AzurLaneModManager.Mods.Characters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AzurLaneModManager.Mods.Data.Configurations;

/// <summary>
/// How a <see cref="Character"/> is stored: its skins go with it.
/// </summary>
internal sealed class CharacterConfiguration : IEntityTypeConfiguration<Character>
{
    public void Configure(EntityTypeBuilder<Character> character) =>
        character.HasMany(entity => entity.Skins)
            .WithOne()
            .HasForeignKey(skin => skin.CharacterId)
            .OnDelete(DeleteBehavior.Cascade);
}
