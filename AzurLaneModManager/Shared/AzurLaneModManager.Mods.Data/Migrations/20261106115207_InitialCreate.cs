using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AzurLaneModManager.Mods.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ModDrafts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ImportedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ExpectsPreview = table.Column<bool>(type: "INTEGER", nullable: false),
                    PreviewReceived = table.Column<bool>(type: "INTEGER", nullable: false),
                    ExpectsCardImage = table.Column<bool>(type: "INTEGER", nullable: false),
                    CardImageReceived = table.Column<bool>(type: "INTEGER", nullable: false),
                    LastActivityUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    PreviewPlacement_CardCenterX = table.Column<double>(type: "REAL", nullable: false),
                    PreviewPlacement_CardCenterY = table.Column<double>(type: "REAL", nullable: false),
                    PreviewPlacement_CardZoom = table.Column<double>(type: "REAL", nullable: false),
                    PreviewPlacement_DetailsZoom = table.Column<double>(type: "REAL", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: false),
                    Authors = table.Column<string>(type: "TEXT", nullable: false),
                    Source = table.Column<string>(type: "TEXT", nullable: true),
                    Category = table.Column<string>(type: "TEXT", nullable: false),
                    SubCategory = table.Column<string>(type: "TEXT", nullable: true),
                    ShipIds = table.Column<string>(type: "TEXT", nullable: false),
                    Tags = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ModDrafts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Mods",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ImportedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    HasPreviewImage = table.Column<bool>(type: "INTEGER", nullable: false),
                    HasCardImage = table.Column<bool>(type: "INTEGER", nullable: false),
                    LastChangedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Revision = table.Column<long>(type: "INTEGER", nullable: false),
                    PreviewPlacement_CardCenterX = table.Column<double>(type: "REAL", nullable: false),
                    PreviewPlacement_CardCenterY = table.Column<double>(type: "REAL", nullable: false),
                    PreviewPlacement_CardZoom = table.Column<double>(type: "REAL", nullable: false),
                    PreviewPlacement_DetailsZoom = table.Column<double>(type: "REAL", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: false),
                    Authors = table.Column<string>(type: "TEXT", nullable: false),
                    Source = table.Column<string>(type: "TEXT", nullable: true),
                    Category = table.Column<string>(type: "TEXT", nullable: false),
                    SubCategory = table.Column<string>(type: "TEXT", nullable: true),
                    ShipIds = table.Column<string>(type: "TEXT", nullable: false),
                    Tags = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Mods", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ModDraftFiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ModId = table.Column<Guid>(type: "TEXT", nullable: false),
                    TargetPath = table.Column<string>(type: "TEXT", nullable: false),
                    ContentHash = table.Column<string>(type: "TEXT", nullable: true),
                    ContentLength = table.Column<long>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ModDraftFiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ModDraftFiles_ModDrafts_ModId",
                        column: x => x.ModId,
                        principalTable: "ModDrafts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ModDraftUnusedFiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ModId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Path = table.Column<string>(type: "TEXT", nullable: false),
                    ContentHash = table.Column<string>(type: "TEXT", nullable: true),
                    ContentLength = table.Column<long>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ModDraftUnusedFiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ModDraftUnusedFiles_ModDrafts_ModId",
                        column: x => x.ModId,
                        principalTable: "ModDrafts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ModFiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ModId = table.Column<Guid>(type: "TEXT", nullable: false),
                    TargetPath = table.Column<string>(type: "TEXT", nullable: false),
                    ContentHash = table.Column<string>(type: "TEXT", nullable: false),
                    ContentLength = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ModFiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ModFiles_Mods_ModId",
                        column: x => x.ModId,
                        principalTable: "Mods",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ModInstallStates",
                columns: table => new
                {
                    ModId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ModInstallStates", x => x.ModId);
                    table.ForeignKey(
                        name: "FK_ModInstallStates_Mods_ModId",
                        column: x => x.ModId,
                        principalTable: "Mods",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ModUnusedFiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ModId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Path = table.Column<string>(type: "TEXT", nullable: false),
                    ContentHash = table.Column<string>(type: "TEXT", nullable: false),
                    ContentLength = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ModUnusedFiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ModUnusedFiles_Mods_ModId",
                        column: x => x.ModId,
                        principalTable: "Mods",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InstalledModFiles",
                columns: table => new
                {
                    ModId = table.Column<Guid>(type: "TEXT", nullable: false),
                    TargetPath = table.Column<string>(type: "TEXT", nullable: false),
                    ContentHash = table.Column<string>(type: "TEXT", nullable: false),
                    ContentLength = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstalledModFiles", x => new { x.ModId, x.TargetPath });
                    table.ForeignKey(
                        name: "FK_InstalledModFiles_ModInstallStates_ModId",
                        column: x => x.ModId,
                        principalTable: "ModInstallStates",
                        principalColumn: "ModId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ModDraftFiles_ModId",
                table: "ModDraftFiles",
                column: "ModId");

            migrationBuilder.CreateIndex(
                name: "IX_ModDraftUnusedFiles_ModId",
                table: "ModDraftUnusedFiles",
                column: "ModId");

            migrationBuilder.CreateIndex(
                name: "IX_ModFiles_ModId",
                table: "ModFiles",
                column: "ModId");

            migrationBuilder.CreateIndex(
                name: "IX_ModUnusedFiles_ModId",
                table: "ModUnusedFiles",
                column: "ModId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InstalledModFiles");

            migrationBuilder.DropTable(
                name: "ModDraftFiles");

            migrationBuilder.DropTable(
                name: "ModDraftUnusedFiles");

            migrationBuilder.DropTable(
                name: "ModFiles");

            migrationBuilder.DropTable(
                name: "ModUnusedFiles");

            migrationBuilder.DropTable(
                name: "ModInstallStates");

            migrationBuilder.DropTable(
                name: "ModDrafts");

            migrationBuilder.DropTable(
                name: "Mods");
        }
    }
}
