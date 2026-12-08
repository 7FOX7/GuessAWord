using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GuessAWord.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddLetterHint : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LetterHints",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Position = table.Column<int>(type: "int", nullable: false),
                    Letter = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: false),
                    RevealAtUTC = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RevealedAtUTC = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DailyRoundId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LetterHints", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LetterHints_DailyRounds_DailyRoundId",
                        column: x => x.DailyRoundId,
                        principalTable: "DailyRounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LetterHints_DailyRoundId_Position",
                table: "LetterHints",
                columns: new[] { "DailyRoundId", "Position" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LetterHints");
        }
    }
}
