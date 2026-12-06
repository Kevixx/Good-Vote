using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Migrations
{
    /// <inheritdoc />
    public partial class AddElectionsBeliefsNewsAndPromises : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "City",
                table: "Elections",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Country",
                table: "Elections",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<List<string>>(
                name: "Positions",
                table: "Elections",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'::text[]");

            migrationBuilder.AddColumn<string>(
                name: "Region",
                table: "Elections",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Scope",
                table: "Elections",
                type: "text",
                nullable: false,
                defaultValue: "National");

            migrationBuilder.AddColumn<List<string>>(
                name: "Beliefs",
                table: "CandidateProfiles",
                type: "text[]",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CandidateElections",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    ElectionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Position = table.Column<string>(type: "text", nullable: false),
                    RegisteredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateElections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CandidateElections_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CandidateElections_Elections_ElectionId",
                        column: x => x.ElectionId,
                        principalTable: "Elections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CandidatePromises",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    ElectionId = table.Column<Guid>(type: "uuid", nullable: true),
                    Title = table.Column<string>(type: "text", nullable: false),
                    Details = table.Column<string>(type: "text", nullable: false),
                    Topic = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    TargetDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidatePromises", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CandidatePromises_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CandidatePromises_Elections_ElectionId",
                        column: x => x.ElectionId,
                        principalTable: "Elections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "NewsItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "text", nullable: false),
                    Summary = table.Column<string>(type: "text", nullable: false),
                    Type = table.Column<string>(type: "text", nullable: false),
                    Outcome = table.Column<string>(type: "text", nullable: false),
                    Scope = table.Column<string>(type: "text", nullable: false),
                    Country = table.Column<string>(type: "text", nullable: true),
                    Region = table.Column<string>(type: "text", nullable: true),
                    City = table.Column<string>(type: "text", nullable: true),
                    IsRelevantToPromise = table.Column<bool>(type: "boolean", nullable: false),
                    PromiseReference = table.Column<string>(type: "text", nullable: true),
                    SourceUrl = table.Column<string>(type: "text", nullable: true),
                    BasePoints = table.Column<int>(type: "integer", nullable: false),
                    PromiseMultiplier = table.Column<int>(type: "integer", nullable: false),
                    AwardedPoints = table.Column<int>(type: "integer", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uuid", nullable: true),
                    ElectionId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    PublishedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NewsItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NewsItems_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_NewsItems_Elections_ElectionId",
                        column: x => x.ElectionId,
                        principalTable: "Elections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "PromiseStatusUpdates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CandidatePromiseId = table.Column<Guid>(type: "uuid", nullable: false),
                    PreviousStatus = table.Column<string>(type: "text", nullable: false),
                    NewStatus = table.Column<string>(type: "text", nullable: false),
                    Rationale = table.Column<string>(type: "text", nullable: false),
                    EvidenceUrl = table.Column<string>(type: "text", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ChangedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PromiseStatusUpdates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PromiseStatusUpdates_CandidatePromises_CandidatePromiseId",
                        column: x => x.CandidatePromiseId,
                        principalTable: "CandidatePromises",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CandidateElections_CandidateProfileId_ElectionId_Position",
                table: "CandidateElections",
                columns: new[] { "CandidateProfileId", "ElectionId", "Position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CandidateElections_ElectionId",
                table: "CandidateElections",
                column: "ElectionId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidatePromises_CandidateProfileId",
                table: "CandidatePromises",
                column: "CandidateProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidatePromises_ElectionId",
                table: "CandidatePromises",
                column: "ElectionId");

            migrationBuilder.CreateIndex(
                name: "IX_NewsItems_CandidateProfileId",
                table: "NewsItems",
                column: "CandidateProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_NewsItems_ElectionId",
                table: "NewsItems",
                column: "ElectionId");

            migrationBuilder.CreateIndex(
                name: "IX_PromiseStatusUpdates_CandidatePromiseId",
                table: "PromiseStatusUpdates",
                column: "CandidatePromiseId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CandidateElections");

            migrationBuilder.DropTable(
                name: "NewsItems");

            migrationBuilder.DropTable(
                name: "PromiseStatusUpdates");

            migrationBuilder.DropTable(
                name: "CandidatePromises");

            migrationBuilder.DropColumn(
                name: "City",
                table: "Elections");

            migrationBuilder.DropColumn(
                name: "Country",
                table: "Elections");

            migrationBuilder.DropColumn(
                name: "Positions",
                table: "Elections");

            migrationBuilder.DropColumn(
                name: "Region",
                table: "Elections");

            migrationBuilder.DropColumn(
                name: "Scope",
                table: "Elections");

            migrationBuilder.DropColumn(
                name: "Beliefs",
                table: "CandidateProfiles");
        }
    }
}
