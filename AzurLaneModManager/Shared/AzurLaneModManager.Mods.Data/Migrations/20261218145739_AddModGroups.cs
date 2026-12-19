using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AzurLaneModManager.Mods.Data.Migrations;

/// <inheritdoc />
public partial class AddModGroups : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ModGroups",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", nullable: false),
                Kind = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ModGroups", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "ModGroupMembers",
            columns: table => new
            {
                GroupId = table.Column<Guid>(type: "TEXT", nullable: false),
                ModId = table.Column<Guid>(type: "TEXT", nullable: false),
                AddedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ModGroupMembers", x => new { x.GroupId, x.ModId });
                table.ForeignKey(
                    name: "FK_ModGroupMembers_ModGroups_GroupId",
                    column: x => x.GroupId,
                    principalTable: "ModGroups",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ModGroupMembers_Mods_ModId",
                    column: x => x.ModId,
                    principalTable: "Mods",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.InsertData(
            table: "ModGroups",
            columns: new[] { "Id", "Kind", "Name" },
            values: new object[] { new Guid("6f0c2a51-3d84-4b7e-9a1c-f5e2b8d40c17"), 10, "Favourites" });

        migrationBuilder.CreateIndex(
            name: "IX_ModGroupMembers_ModId",
            table: "ModGroupMembers",
            column: "ModId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ModGroupMembers");

        migrationBuilder.DropTable(
            name: "ModGroups");
    }
}
