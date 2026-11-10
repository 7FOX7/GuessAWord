using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GuessAWord.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddNoAction : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TriedWords_DailyRounds_DailyRoundId",
                table: "TriedWords");

            migrationBuilder.AddForeignKey(
                name: "FK_TriedWords_DailyRounds_DailyRoundId",
                table: "TriedWords",
                column: "DailyRoundId",
                principalTable: "DailyRounds",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TriedWords_DailyRounds_DailyRoundId",
                table: "TriedWords");

            migrationBuilder.AddForeignKey(
                name: "FK_TriedWords_DailyRounds_DailyRoundId",
                table: "TriedWords",
                column: "DailyRoundId",
                principalTable: "DailyRounds",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
