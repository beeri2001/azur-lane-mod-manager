using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AzurLaneModManager.DesktopApp.Uploads.Data.Migrations
{
    /// <inheritdoc />
    public partial class RenameShipIdsToShipOrCharacterIds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ModDraft_ShipIds",
                table: "ProposedMods",
                newName: "ModDraft_ShipOrCharacterIds");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ModDraft_ShipOrCharacterIds",
                table: "ProposedMods",
                newName: "ModDraft_ShipIds");
        }
    }
}
