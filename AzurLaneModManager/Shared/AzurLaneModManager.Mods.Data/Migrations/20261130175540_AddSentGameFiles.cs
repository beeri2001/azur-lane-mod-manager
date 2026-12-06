using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AzurLaneModManager.Mods.Data.Migrations;

/// <inheritdoc />
public partial class AddSentGameFiles : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "SentGameFiles",
            columns: table => new
            {
                TargetPath = table.Column<string>(type: "TEXT", nullable: false),
                ContentLength = table.Column<long>(type: "INTEGER", nullable: false),
                LastWriteTimeUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                ContentHash = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SentGameFiles", x => x.TargetPath);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "SentGameFiles");
    }
}
