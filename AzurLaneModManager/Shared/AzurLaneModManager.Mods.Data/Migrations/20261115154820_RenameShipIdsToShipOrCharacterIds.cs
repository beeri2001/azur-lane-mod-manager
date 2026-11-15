using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AzurLaneModManager.Mods.Data.Migrations
{
    /// <inheritdoc />
    public partial class RenameShipIdsToShipOrCharacterIds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ShipIds",
                table: "Mods",
                newName: "ShipOrCharacterIds");

            migrationBuilder.RenameColumn(
                name: "ShipIds",
                table: "ModDrafts",
                newName: "ShipOrCharacterIds");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ShipOrCharacterIds",
                table: "Mods",
                newName: "ShipIds");

            migrationBuilder.RenameColumn(
                name: "ShipOrCharacterIds",
                table: "ModDrafts",
                newName: "ShipIds");
        }
    }
}
