using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AzurLaneModManager.Mods.Data.Migrations
{
    /// <summary>
    /// The category of a painting of a character that is not a ship, "story-painting" before, is "character-painting".
    /// </summary>
    public partial class RenameStoryPaintingCategory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE \"Mods\" SET \"Category\" = 'character-painting' WHERE \"Category\" = 'story-painting';");
            migrationBuilder.Sql("UPDATE \"ModDrafts\" SET \"Category\" = 'character-painting' WHERE \"Category\" = 'story-painting';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE \"Mods\" SET \"Category\" = 'story-painting' WHERE \"Category\" = 'character-painting';");
            migrationBuilder.Sql("UPDATE \"ModDrafts\" SET \"Category\" = 'story-painting' WHERE \"Category\" = 'character-painting';");
        }
    }
}
