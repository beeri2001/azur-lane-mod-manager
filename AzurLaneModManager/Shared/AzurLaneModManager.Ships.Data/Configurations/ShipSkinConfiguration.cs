using AzurLaneModManager.Ships.Skins;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AzurLaneModManager.Ships.Data.Configurations;

/// <summary>
/// How a <see cref="ShipSkin"/> is stored: under the game's own id, and found by its painting key.
/// </summary>
internal sealed class ShipSkinConfiguration : IEntityTypeConfiguration<ShipSkin>
{
    public void Configure(EntityTypeBuilder<ShipSkin> shipSkin)
    {
        shipSkin.Property(entity => entity.Id).ValueGeneratedNever();
        shipSkin.HasIndex(entity => entity.PaintingKey).IsUnique();
    }
}
