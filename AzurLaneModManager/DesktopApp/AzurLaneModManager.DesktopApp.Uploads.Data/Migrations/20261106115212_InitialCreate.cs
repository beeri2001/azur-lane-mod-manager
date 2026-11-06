using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AzurLaneModManager.DesktopApp.Uploads.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ProposedMods",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ModDraft_FilePaths = table.Column<string>(type: "TEXT", nullable: false),
                    ModDraft_UnusedFilePaths = table.Column<string>(type: "TEXT", nullable: false),
                    ModDraft_HasPreviewImage = table.Column<bool>(type: "INTEGER", nullable: false),
                    ModDraft_HasCardImage = table.Column<bool>(type: "INTEGER", nullable: false),
                    ModDraft_PreviewPlacement_CardCenterX = table.Column<double>(type: "REAL", nullable: false),
                    ModDraft_PreviewPlacement_CardCenterY = table.Column<double>(type: "REAL", nullable: false),
                    ModDraft_PreviewPlacement_CardZoom = table.Column<double>(type: "REAL", nullable: false),
                    ModDraft_PreviewPlacement_DetailsZoom = table.Column<double>(type: "REAL", nullable: false),
                    ModDraft_Name = table.Column<string>(type: "TEXT", nullable: false),
                    ModDraft_Description = table.Column<string>(type: "TEXT", nullable: false),
                    ModDraft_Authors = table.Column<string>(type: "TEXT", nullable: false),
                    ModDraft_Source = table.Column<string>(type: "TEXT", nullable: true),
                    ModDraft_Category = table.Column<string>(type: "TEXT", nullable: false),
                    ModDraft_SubCategory = table.Column<string>(type: "TEXT", nullable: true),
                    ModDraft_ShipIds = table.Column<string>(type: "TEXT", nullable: false),
                    ModDraft_Tags = table.Column<string>(type: "TEXT", nullable: false),
                    PreviewImagePath = table.Column<string>(type: "TEXT", nullable: true),
                    IsPreviewCreated = table.Column<bool>(type: "INTEGER", nullable: false),
                    SourcePath = table.Column<string>(type: "TEXT", nullable: false),
                    Layout = table.Column<int>(type: "INTEGER", nullable: false),
                    ManualReviewReasons = table.Column<string>(type: "TEXT", nullable: false),
                    MissingFilePaths = table.Column<string>(type: "TEXT", nullable: false),
                    LeftOutFilePaths = table.Column<string>(type: "TEXT", nullable: false),
                    UnusedFilePaths = table.Column<string>(type: "TEXT", nullable: false),
                    UnusedFileSourcePaths = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProposedMods", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FailedUploads",
                columns: table => new
                {
                    ProposedModId = table.Column<Guid>(type: "TEXT", nullable: false),
                    IsChecked = table.Column<bool>(type: "INTEGER", nullable: false),
                    Outcome = table.Column<int>(type: "INTEGER", nullable: false),
                    LeftDraftId = table.Column<Guid>(type: "TEXT", nullable: true),
                    LeftDraftServer = table.Column<string>(type: "TEXT", nullable: true),
                    FailedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FailedUploads", x => x.ProposedModId);
                    table.ForeignKey(
                        name: "FK_FailedUploads_ProposedMods_ProposedModId",
                        column: x => x.ProposedModId,
                        principalTable: "ProposedMods",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProposedFiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    SourcePath = table.Column<string>(type: "TEXT", nullable: false),
                    FileName = table.Column<string>(type: "TEXT", nullable: false),
                    GameDirectory = table.Column<string>(type: "TEXT", nullable: true),
                    IsChangedSinceExport = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsNamedOtherwise = table.Column<bool>(type: "INTEGER", nullable: false),
                    Position = table.Column<int>(type: "INTEGER", nullable: false),
                    ProposedModId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProposedFiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProposedFiles_ProposedMods_ProposedModId",
                        column: x => x.ProposedModId,
                        principalTable: "ProposedMods",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FailedUploads_FailedAtUtc",
                table: "FailedUploads",
                column: "FailedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_ProposedFiles_ProposedModId",
                table: "ProposedFiles",
                column: "ProposedModId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FailedUploads");

            migrationBuilder.DropTable(
                name: "ProposedFiles");

            migrationBuilder.DropTable(
                name: "ProposedMods");
        }
    }
}
