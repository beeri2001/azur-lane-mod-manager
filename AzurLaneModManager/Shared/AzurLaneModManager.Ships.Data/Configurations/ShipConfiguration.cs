using AzurLaneModManager.Ships;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AzurLaneModManager.Ships.Data.Configurations;

/// <summary>
/// How a <see cref="Ship"/> is stored: under the game's own id, with its skins going with it.
/// </summary>
internal sealed class ShipConfiguration : IEntityTypeConfiguration<Ship>
{
    public void Configure(EntityTypeBuilder<Ship> ship)
    {
        ship.Property(entity => entity.Id).ValueGeneratedNever();
        ship.HasMany(entity => entity.Skins)
            .WithOne()
            .HasForeignKey(skin => skin.ShipId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
