using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GuessAWord.Data.Migrations
{
    /// <inheritdoc />
    public partial class DeleteUnusedDailyRoundId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BalanceTransactions_DailyRounds_DailyRoundId",
                table: "BalanceTransactions");

            migrationBuilder.DropIndex(
                name: "IX_BalanceTransactions_DailyRoundId",
                table: "BalanceTransactions");

            migrationBuilder.DropColumn(
                name: "DailyRoundId",
                table: "BalanceTransactions");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DailyRoundId",
                table: "BalanceTransactions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_BalanceTransactions_DailyRoundId",
                table: "BalanceTransactions",
                column: "DailyRoundId");

            migrationBuilder.AddForeignKey(
                name: "FK_BalanceTransactions_DailyRounds_DailyRoundId",
                table: "BalanceTransactions",
                column: "DailyRoundId",
                principalTable: "DailyRounds",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
