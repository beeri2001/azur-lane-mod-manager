using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AzurLaneModManager.DesktopApp.Uploads.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemoveModTags : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ModDraft_Tags",
                table: "ProposedMods");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ModDraft_Tags",
                table: "ProposedMods",
                type: "TEXT",
                nullable: false,
                defaultValue: "");
        }
    }
}
