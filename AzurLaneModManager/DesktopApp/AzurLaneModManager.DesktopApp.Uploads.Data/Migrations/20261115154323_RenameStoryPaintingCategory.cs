using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AzurLaneModManager.DesktopApp.Uploads.Data.Migrations
{
    /// <summary>
    /// The category of a painting of a character that is not a ship, "story-painting" before, is "character-painting".
    /// </summary>
    public partial class RenameStoryPaintingCategory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE \"ProposedMods\" SET \"ModDraft_Category\" = 'character-painting' WHERE \"ModDraft_Category\" = 'story-painting';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE \"ProposedMods\" SET \"ModDraft_Category\" = 'story-painting' WHERE \"ModDraft_Category\" = 'character-painting';");
        }
    }
}
