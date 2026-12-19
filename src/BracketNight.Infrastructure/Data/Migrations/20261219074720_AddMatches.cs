using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BracketNight.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMatches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Matches",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TournamentId = table.Column<int>(type: "int", nullable: false),
                    Round = table.Column<int>(type: "int", nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false),
                    PlayerOneEntryId = table.Column<int>(type: "int", nullable: true),
                    PlayerTwoEntryId = table.Column<int>(type: "int", nullable: true),
                    ScoreOne = table.Column<int>(type: "int", nullable: true),
                    ScoreTwo = table.Column<int>(type: "int", nullable: true),
                    WinnerEntryId = table.Column<int>(type: "int", nullable: true),
                    NextMatchId = table.Column<int>(type: "int", nullable: true),
                    IsBye = table.Column<bool>(type: "bit", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FinishedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Matches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Matches_Entries_PlayerOneEntryId",
                        column: x => x.PlayerOneEntryId,
                        principalTable: "Entries",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Matches_Entries_PlayerTwoEntryId",
                        column: x => x.PlayerTwoEntryId,
                        principalTable: "Entries",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Matches_Entries_WinnerEntryId",
                        column: x => x.WinnerEntryId,
                        principalTable: "Entries",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Matches_Matches_NextMatchId",
                        column: x => x.NextMatchId,
                        principalTable: "Matches",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Matches_Tournaments_TournamentId",
                        column: x => x.TournamentId,
                        principalTable: "Tournaments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Matches_NextMatchId",
                table: "Matches",
                column: "NextMatchId");

            migrationBuilder.CreateIndex(
                name: "IX_Matches_PlayerOneEntryId",
                table: "Matches",
                column: "PlayerOneEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_Matches_PlayerTwoEntryId",
                table: "Matches",
                column: "PlayerTwoEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_Matches_TournamentId_Round_Position",
                table: "Matches",
                columns: new[] { "TournamentId", "Round", "Position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Matches_WinnerEntryId",
                table: "Matches",
                column: "WinnerEntryId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Matches");
        }
    }
}
