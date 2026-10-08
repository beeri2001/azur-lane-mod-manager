using AzurLaneModManager.Mods.Characters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AzurLaneModManager.Mods.Data.Configurations;

/// <summary>
/// How a <see cref="CharacterSkin"/> is stored: its files go with it.
/// </summary>
internal sealed class CharacterSkinConfiguration : IEntityTypeConfiguration<CharacterSkin>
{
    public void Configure(EntityTypeBuilder<CharacterSkin> characterSkin) =>
        characterSkin.HasMany(entity => entity.Files)
            .WithOne()
            .HasForeignKey(file => file.CharacterSkinId)
            .OnDelete(DeleteBehavior.Cascade);
}
