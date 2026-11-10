using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GuessAWord.Data.Migrations
{
    /// <inheritdoc />
    public partial class SetToSetNull : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DailyRounds_AspNetUsers_WinnerUserId",
                table: "DailyRounds");

            migrationBuilder.AddForeignKey(
                name: "FK_DailyRounds_AspNetUsers_WinnerUserId",
                table: "DailyRounds",
                column: "WinnerUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DailyRounds_AspNetUsers_WinnerUserId",
                table: "DailyRounds");

            migrationBuilder.AddForeignKey(
                name: "FK_DailyRounds_AspNetUsers_WinnerUserId",
                table: "DailyRounds",
                column: "WinnerUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
