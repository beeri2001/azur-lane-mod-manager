using AzurLaneModManager.Mods.Groups;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AzurLaneModManager.Mods.Data.Configurations;

/// <summary>
/// How a <see cref="ModGroup"/> is stored: it owns its members, and they go with it.
/// The favourites group comes with the catalog, so every catalog has it, under the same id on the Api and the phone.
/// </summary>
internal sealed class ModGroupConfiguration : IEntityTypeConfiguration<ModGroup>
{
    private static readonly Guid FavouritesId = new Guid("6f0c2a51-3d84-4b7e-9a1c-f5e2b8d40c17");

    public void Configure(EntityTypeBuilder<ModGroup> group)
    {
        group.HasMany(entity => entity.Members)
            .WithOne()
            .HasForeignKey(member => member.GroupId)
            .OnDelete(DeleteBehavior.Cascade);

        // Never change these values: the migration generated for that would write them over whatever the catalog has by then.
        // A change to them needs a hand-written migration.
        group.HasData(new ModGroup { Id = FavouritesId, Name = "Favourites", Kind = ModGroupKind.Favourites });
    }
}
