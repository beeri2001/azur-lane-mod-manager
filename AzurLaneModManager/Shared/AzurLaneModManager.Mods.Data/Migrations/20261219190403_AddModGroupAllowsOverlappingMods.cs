using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AzurLaneModManager.Mods.Data.Migrations;

/// <inheritdoc />
public partial class AddModGroupAllowsOverlappingMods : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "AllowsOverlappingMods",
            table: "ModGroups",
            type: "INTEGER",
            nullable: false,
            defaultValue: false);

        migrationBuilder.UpdateData(
            table: "ModGroups",
            keyColumn: "Id",
            keyValue: new Guid("6f0c2a51-3d84-4b7e-9a1c-f5e2b8d40c17"),
            column: "AllowsOverlappingMods",
            value: false);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "AllowsOverlappingMods",
            table: "ModGroups");
    }
}
