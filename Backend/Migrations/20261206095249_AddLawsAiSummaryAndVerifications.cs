using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Migrations
{
    /// <inheritdoc />
    public partial class AddLawsAiSummaryAndVerifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AiSummary",
                table: "NewsItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LawDocumentText",
                table: "NewsItems",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "NewsItemPoliticianAttachments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    NewsItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    Role = table.Column<string>(type: "text", nullable: false),
                    Outcome = table.Column<string>(type: "text", nullable: false),
                    IsRelevantToPromise = table.Column<bool>(type: "boolean", nullable: false),
                    BasePoints = table.Column<int>(type: "integer", nullable: false),
                    PromiseMultiplier = table.Column<int>(type: "integer", nullable: false),
                    AwardedPoints = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NewsItemPoliticianAttachments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NewsItemPoliticianAttachments_CandidateProfiles_CandidatePr~",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_NewsItemPoliticianAttachments_NewsItems_NewsItemId",
                        column: x => x.NewsItemId,
                        principalTable: "NewsItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NewsItemReactions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    NewsItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReactionType = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NewsItemReactions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NewsItemReactions_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_NewsItemReactions_NewsItems_NewsItemId",
                        column: x => x.NewsItemId,
                        principalTable: "NewsItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_NewsItemPoliticianAttachments_CandidateProfileId",
                table: "NewsItemPoliticianAttachments",
                column: "CandidateProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_NewsItemPoliticianAttachments_NewsItemId_CandidateProfileId",
                table: "NewsItemPoliticianAttachments",
                columns: new[] { "NewsItemId", "CandidateProfileId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NewsItemReactions_CandidateProfileId",
                table: "NewsItemReactions",
                column: "CandidateProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_NewsItemReactions_NewsItemId_CandidateProfileId",
                table: "NewsItemReactions",
                columns: new[] { "NewsItemId", "CandidateProfileId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NewsItemPoliticianAttachments");

            migrationBuilder.DropTable(
                name: "NewsItemReactions");

            migrationBuilder.DropColumn(
                name: "AiSummary",
                table: "NewsItems");

            migrationBuilder.DropColumn(
                name: "LawDocumentText",
                table: "NewsItems");
        }
    }
}
