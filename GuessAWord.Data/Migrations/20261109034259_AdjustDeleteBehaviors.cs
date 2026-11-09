using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GuessAWord.Data.Migrations
{
    /// <inheritdoc />
    public partial class AdjustDeleteBehaviors : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DailyRounds_AspNetUsers_WinnerUserId",
                table: "DailyRounds");

            migrationBuilder.DropForeignKey(
                name: "FK_TriedWords_DailyRounds_DailyRoundId",
                table: "TriedWords");

            migrationBuilder.AddForeignKey(
                name: "FK_DailyRounds_AspNetUsers_WinnerUserId",
                table: "DailyRounds",
                column: "WinnerUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_TriedWords_DailyRounds_DailyRoundId",
                table: "TriedWords",
                column: "DailyRoundId",
                principalTable: "DailyRounds",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DailyRounds_AspNetUsers_WinnerUserId",
                table: "DailyRounds");

            migrationBuilder.DropForeignKey(
                name: "FK_TriedWords_DailyRounds_DailyRoundId",
                table: "TriedWords");

            migrationBuilder.AddForeignKey(
                name: "FK_DailyRounds_AspNetUsers_WinnerUserId",
                table: "DailyRounds",
                column: "WinnerUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_TriedWords_DailyRounds_DailyRoundId",
                table: "TriedWords",
                column: "DailyRoundId",
                principalTable: "DailyRounds",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
