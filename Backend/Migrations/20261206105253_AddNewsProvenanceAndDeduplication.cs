using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Migrations
{
    /// <inheritdoc />
    public partial class AddNewsProvenanceAndDeduplication : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ExternalSourceId",
                table: "NewsItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceName",
                table: "NewsItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceOwnership",
                table: "NewsItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceTier",
                table: "NewsItems",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_NewsItems_SourceName_ExternalSourceId",
                table: "NewsItems",
                columns: new[] { "SourceName", "ExternalSourceId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_NewsItems_SourceName_ExternalSourceId",
                table: "NewsItems");

            migrationBuilder.DropColumn(
                name: "ExternalSourceId",
                table: "NewsItems");

            migrationBuilder.DropColumn(
                name: "SourceName",
                table: "NewsItems");

            migrationBuilder.DropColumn(
                name: "SourceOwnership",
                table: "NewsItems");

            migrationBuilder.DropColumn(
                name: "SourceTier",
                table: "NewsItems");
        }
    }
}
